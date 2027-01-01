using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class InstallationOrderCheckpoint
    {
        public string unit, reference;
        public int slot;
        public bool recover, repair, automaticRepair, approaching;
        public Vector3 point;
        public float yaw;
        public double remaining;

        internal bool Valid => ValidFor(FacilityRetrievalPolicy.Default);

        internal bool ValidFor(FacilityRetrievalPolicy retrieval) => !string.IsNullOrEmpty(unit) && Guid.TryParseExact(reference, "N", out _) &&
            CheckpointNumber.Time(remaining) && CheckpointNumber.Vector(point) && float.IsFinite(yaw) &&
            (!automaticRepair || repair) && (!approaching || (!recover && (!repair || automaticRepair) && remaining == 0)) && (repair ? !recover && slot == -1 && remaining == 0 :
                recover ? slot == -1 && retrieval.AllowsRemaining(remaining) :
                slot >= 0 && slot < UnitInventory.GeneralSlots);
    }

    public sealed partial class Encounter
    {
        // These orders reserve no resources or cells until they actually complete.
        private static bool SupportsInstallationCheckpoint(InstallationKind? kind) =>
            kind is InstallationKind.Light or InstallationKind.Barricade or InstallationKind.Campfire or InstallationKind.Generator or InstallationKind.SupplyStorage
                or InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.OccupiedStation
                or InstallationKind.EngineerAirFacility or InstallationKind.EngineerGroundFacility;

        private static bool SupportsRepairCheckpoint(InstallationKind? kind) =>
            kind is InstallationKind.Light or InstallationKind.Generator or InstallationKind.Campfire or InstallationKind.Barricade or
                InstallationKind.SupplyStorage or InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.OccupiedStation or
                InstallationKind.EngineerAirFacility or InstallationKind.EngineerGroundFacility or InstallationKind.SurveyFacility or
                InstallationKind.TrainingTankSupport or InstallationKind.StaticExplorationSupport or InstallationKind.ReconRadar;

        internal bool HasUnrestorableInstallationOrder
        {
            get
            {
                foreach (var order in installationOrders.Values)
                    if (!(order.Action == InstallationAction.Place && SupportsInstallationCheckpoint(order.Item?.Definition.Installation)) &&
                        !(order.Action == InstallationAction.Recover && SupportsInstallationCheckpoint(order.Target?.Kind)) &&
                        !(order.Action == InstallationAction.Repair && SupportsRepairCheckpoint(order.Target?.Kind)))
                        return true;
                return false;
            }
        }

        private InstallationOrderCheckpoint[] CaptureInstallationOrders(double now)
        {
            var rows = new List<InstallationOrderCheckpoint>(installationOrders.Count);
            foreach (var (actor, order) in installationOrders)
            {
                if (!CanContinueInstallation(actor, order.Approaching)) continue;
                if (order.Action == InstallationAction.Place && !CanContinueSupportPlacement(actor, order, now)) continue;
                bool recover = order.Action == InstallationAction.Recover;
                bool repair = order.Action == InstallationAction.Repair;
                if (recover && !CanContinueRecovery(actor, order.Target)) continue;
                if (repair && !(order.AutomaticRepair ? CanRepairInstallation(actor, order.Target) : CanWorkOnRepair(actor, order.Target))) continue;
                if (order.AutomaticRepair && !CanContinueAutomaticRepair(actor, order, checkManualFrame: false)) continue;
                rows.Add(new InstallationOrderCheckpoint
                {
                    unit = actor.InstallationOwner.UnitId,
                    reference = (recover || repair ? order.Target.EntityId : order.Item.InstanceId).ToString("N"),
                    slot = recover || repair ? -1 : order.Slot,
                    recover = recover,
                    repair = repair,
                    automaticRepair = order.AutomaticRepair,
                    approaching = order.Approaching,
                    remaining = repair || order.Approaching ? 0 : CheckpointNumber.Remaining(order.EndsAt, now),
                    point = order.Point,
                    yaw = order.Yaw
                });
            }
            return rows.ToArray();
        }

        private bool RestoreInstallationOrder(InstallationOrderCheckpoint row, Combatant actor,
            IReadOnlyDictionary<string, InstalledStructure> structures, double now)
        {
            if (!CanContinueInstallation(actor, row.approaching) &&
                !(row.approaching && CanContinueInstallation(actor))) return false;
            var order = new InstallationOrder { EndsAt = now + row.remaining };
            if (row.repair)
            {
                var target = Find(structures, row.reference);
                if (!SupportsRepairCheckpoint(target?.Kind) ||
                    !(row.automaticRepair ? CanRepairInstallation(actor, target) : CanWorkOnRepair(actor, target))) return false;
                order.Action = InstallationAction.Repair;
                order.Target = target;
                order.AutomaticRepair = row.automaticRepair;
                if (order.AutomaticRepair)
                {
                    // Legacy reservations can be outside the new contact distance.
                    if (!CanWorkOnRepair(actor, target) && !StartAutomaticRepairApproach(actor, order)) return false;
                    if (!order.Approaching && actor.Current == Order.Move) actor.ApplyOrder(Order.Stop, null);
                    if (!CanContinueAutomaticRepair(actor, order, checkManualFrame: false))
                    {
                        if (order.Approaching) actor.ApplyOrder(Order.Stop, null);
                        return true;
                    }
                }
            }
            else if (row.recover)
            {
                var target = Find(structures, row.reference);
                if (!SupportsInstallationCheckpoint(target?.Kind) || !CanInteractWithInstallation(actor, target) || !target.Recoverable)
                    return false;
                // Older checkpoints could retain a recovery after the member's inventory filled.
                // Leave the intact facility in the world and drop that now-invalid order.
                if (InstalledStructure.SupportsRecoveryPlanning(target.Kind) &&
                    !target.HasSupportRecoverySpace(actor.InstallationOwner.Inventory)) return true;
                order.Action = InstallationAction.Recover;
                order.Target = target;
            }
            else
            {
                var inventory = actor.InstallationOwner.Inventory;
                var item = inventory?.At(row.slot);
                if (!SupportsInstallationCheckpoint(item?.Definition.Installation) || item.InstanceId.ToString("N") != row.reference ||
                    row.remaining > item.Definition.Duration || inventory.IsUsing ||
                    !CanTargetInstallation(actor, row.point, item.Definition.Installation, row.yaw, now))
                    return false;
                bool inContact = CanWorkAtInstallation(actor.transform.position, row.point, item.Definition.Installation, row.yaw);
                if (row.approaching)
                {
                    if (inContact)
                    {
                        actor.ApplyOrder(Order.Stop, null);
                        order.EndsAt = now + item.Definition.Duration;
                    }
                    else
                    {
                        if (GetComponent<UnitCommand>()?.TryInstallationApproach(actor.InstallationOwner, row.point,
                                item.Definition.Installation, row.yaw, encounter: this) != true)
                        {
                            actor.ApplyOrder(Order.Stop, null);
                            return false;
                        }
                        order.Approaching = true;
                    }
                }
                else if (!inContact) return false;
                order.Action = InstallationAction.Place;
                order.Item = item;
                order.Slot = row.slot;
                order.Point = row.point;
                order.Yaw = row.yaw;
            }

            return installationOrders.TryAdd(actor, order);
        }
    }
}
