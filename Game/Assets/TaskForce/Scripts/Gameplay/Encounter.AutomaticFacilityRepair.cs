using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private double nextAutomaticRepairScan;

        internal void SetAutomaticFacilityRepair(SquadUnit unit, bool enabled)
        {
            if (!CanHandleInventory(unit) || unit.GetComponent<Combatant>().ClassRole != ClassSkills.Engineer) return;
            unit.AutomaticFacilityRepair = enabled;
            if (enabled) return;
            var actor = unit.GetComponent<Combatant>();
            if (installationOrders.TryGetValue(actor, out var order) && order.AutomaticRepair)
                CancelInstallationOrder(actor);
        }

        private static double AutomaticRepairEnergy(Combatant actor)
        {
            int percent = AutoMedicineRules.ReservePercent(actor.InstallationOwner.AutoMedicalReserve);
            // Until the player configures a reserve, automatic work spends no MP.
            return percent < 0 ? 0 : Math.Max(0, actor.Energy - actor.MaximumEnergy * (percent / 100d));
        }

        private bool CanAutoRepairActor(Combatant actor, bool checkManualFrame, bool approaching = false)
        {
            var unit = actor.InstallationOwner;
            bool available = approaching
                ? actor.Current == Order.Move && unit.Navigation.HasDestination
                : actor.Current == Order.Stop && !unit.Navigation.HasDestination ||
                    actor.Current == Order.Move && unit.Navigation.PathFinished(out bool arrived) && arrived;
            return unit.AutomaticFacilityRepair && actor.CanUseSkill && !unit.HasExtracted && available &&
                actor.CanRepairInstallations && !actor.ActiveSkillSuppressed && !unit.Inventory.IsUsing &&
                unit.SkillOrders.Pending == 0 && (!checkManualFrame || !unit.SkillOrders.HandledManualOrderThisFrame) &&
                unit.Navigation.OccupiedStation == null &&
                actor.CurrentMagazineAction == MagazineAction.None && AutomaticRepairEnergy(actor) > 0;
        }

        private bool CanAutoRepairSite(Combatant actor, InstalledStructure site) =>
            (site?.SupportsAutomaticRepair == true || site?.Kind == InstallationKind.StaticExplorationSupport) &&
            CanRepairInstallation(actor, site);

        private bool IsFacilityReservedForManualWork(InstalledStructure site)
        {
            foreach (var order in installationOrders.Values)
                if (!order.AutomaticRepair && order.Target == site) return true;
            foreach (var unit in squad)
                if (unit.SkillOrders?.HasReservedFacilityRepair(site) == true) return true;
            return false;
        }

        private bool CanContinueAutomaticRepair(Combatant actor, InstallationOrder order, bool checkManualFrame = true) =>
            CanAutoRepairActor(actor, checkManualFrame, order.Approaching) &&
            CanAutoRepairSite(actor, order.Target) &&
            !IsFacilityReservedForManualWork(order.Target) &&
            GetComponent<RtsInputController>()?.HasManualAimFor(actor.InstallationOwner) != true;

        private bool StartAutomaticRepairApproach(Combatant actor, InstallationOrder order)
        {
            var target = order.Target;
            order.Approaching = GetComponent<UnitCommand>()?.TryInstallationApproach(actor.InstallationOwner,
                target.transform.position, target.Kind, target.transform.eulerAngles.y, encounter: this) == true;
            return order.Approaching;
        }

        internal void AdvanceAutomaticFacilityRepair(double now)
        {
            if (Evacuation == null || MatchEnded || Time.timeScale <= 0 || now < nextAutomaticRepairScan) return;
            nextAutomaticRepairScan = now + AutoMedicineInterval;
            var command = GetComponent<UnitCommand>();
            if (command == null || !command.AcceptsWorldInput || GetComponent<FormationPanel>()?.BlocksWorldInput == true) return;

            var input = GetComponent<RtsInputController>();
            foreach (var actor in squadCombatants)
            {
                if (!CanAutoRepairActor(actor, checkManualFrame: true) || InstallationActionLabel(actor) != null ||
                    input?.HasManualAimFor(actor.InstallationOwner) == true) continue;

                InstalledStructure candidate = null;
                double bestRatio = .8;
                foreach (var site in AutomaticRepairCandidates())
                {
                    if (!CanAutoRepairSite(actor, site) || IsFacilityReservedForManualWork(site)) continue;
                    double ratio = site.Health / site.MaximumHealth;
                    // Keep the first registered facility when several have the same lowest ratio.
                    if (ratio >= bestRatio) continue;
                    bestRatio = ratio;
                    candidate = site;
                }

                if (candidate == null) continue;
                var order = new InstallationOrder
                {
                    Action = InstallationAction.Repair,
                    Target = candidate,
                    AutomaticRepair = true
                };
                if (!CanWorkOnRepair(actor, candidate))
                {
                    if (!StartAutomaticRepairApproach(actor, order)) continue;
                }
                else if (actor.Current == Order.Move) actor.ApplyOrder(Order.Stop, null);
                installationOrders.Add(actor, order);
            }
        }
    }
}
