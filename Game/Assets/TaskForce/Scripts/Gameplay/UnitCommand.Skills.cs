using System;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private SquadUnit activeSkillUnit;
        internal bool AuxiliarySkills { get; private set; }
        internal SquadUnit ActiveSkillUnit
        {
            get
            {
                SquadUnit first = null;
                foreach (var unit in selection.Selected)
                {
                    if (unit == null || unit.HasExtracted || unit.SkillOrders == null ||
                        !unit.TryGetComponent<Combatant>(out var actor) || !actor.Alive) continue;
                    first ??= unit;
                    if (unit == activeSkillUnit) return unit;
                }
                return first;
            }
        }

        internal void CycleActiveSkillUnit()
        {
            var current = ActiveSkillUnit;
            if (current == null) return;
            bool next = false;
            foreach (var unit in selection.Selected)
            {
                if (unit == null || unit.HasExtracted || unit.SkillOrders == null ||
                    !unit.TryGetComponent<Combatant>(out var actor) || !actor.Alive) continue;
                if (next)
                {
                    activeSkillUnit = unit;
                    CancelResearchOutsideActiveSelection();
                    return;
                }
                next = unit == current;
            }
            activeSkillUnit = null;
            CancelResearchOutsideActiveSelection();
        }

        internal void CancelResearchOutsideActiveSelection()
        {
            // Restore stages selection while paused, before its saved orders may receive input.
            if (!AcceptsWorldInput || !HasMapSettlement) return;
            var member = ActiveSkillUnit;
            foreach (var unit in SquadMembers)
                if (unit != null && unit != member)
                    unit.SkillOrders?.CancelObjective(SurvivalObjectiveRules.Research);
        }

        internal void ToggleAuxiliarySkills() => AuxiliarySkills = !AuxiliarySkills;

        internal SkillDefinition ActiveDefinition(GrowthSkill slot) =>
            SkillCatalog.Resolve(ActiveSkillUnit?.DeploymentMember?.RoleId, slot, AuxiliarySkills);

        internal bool RequestMagazineAction(MagazineAction action)
        {
            var unit = ActiveSkillUnit;
            return IsMapPreview && AcceptsWorldInput && Time.timeScale > 0 && unit != null &&
                unit.GetComponent<Combatant>().BeginMagazineAction(action, Time.timeAsDouble, manual: true);
        }

        internal SkillResult UseSkill(SquadUnit source, SkillDefinition skill, SkillTarget target, bool append)
        {
            if (!IsMapPreview || !AcceptsWorldInput || source == null || source != ActiveSkillUnit || Time.timeScale <= 0)
                return SkillResult.Blocked;
            if (source.SkillOrders.BlocksNewSkill(skill)) return SkillResult.Silenced;
            if (skill == ClassSkills.CreatureLink && ActiveEncounter.HasCreatureLink(source))
            {
                var owner = source.GetComponent<Combatant>();
                if (!owner.CanUseIsolatedVitalSkill(DevelopmentDemolition.RoleId)) return SkillResult.Blocked;
                return ActiveEncounter.TryCompleteCreatureLink(owner, Time.timeAsDouble)
                    ? SkillResult.Applied : SkillResult.InvalidTarget;
            }
            if (skill == ClassSkills.MarkerRecovery && source.TryGetComponent<Combatant>(out var caster) &&
                !ActiveEncounter.TrySelectDemolitionMarker(caster, target.Point, out target)) return SkillResult.InvalidTarget;
            if (ClassSkills.IsLogisticsSupply(skill?.Id))
            {
                if (!skill.TryRank(source.Progression, out var rank)) return SkillResult.Locked;
                if (!ActiveEncounter.TryPlanLogisticsSupply(source, skill, target, rank, out var order, recordMissingCandidate: true)) return SkillResult.InvalidTarget;
                target = order;
            }
            else if (skill?.Id == ClassSkills.RadioSupplyId)
            {
                if (!skill.TryRank(source.Progression, out _)) return SkillResult.Locked;
                if (!ActiveEncounter.TryPlanRadioSupply(target, out var landing)) return SkillResult.InvalidTarget;
                target = landing;
            }
            return source.SkillOrders.Submit(skill, target, append, Time.timeAsDouble,
                (point, range) => IsFacilityApproach(skill)
                    ? TryFacilitySkillApproach(source, skill, target.Structure, point, target.Yaw)
                    : TryQueuedMove(source.Navigation, point, range, skill?.RequiresContact == true));
        }

        internal event Action<string, SkillResult> ObjectiveInteractionChanged;

        internal bool InteractWithObjective(SurvivalObjectives.Site site)
        {
            if (!AcceptsWorldInput || !ActiveEncounter.InteractWithObjective(ActiveSkillUnit, site)) return false;
            ReportObjectiveResult(site.Id, SkillResult.Applied);
            return true;
        }

        internal SkillResult ApproachObjective(SurvivalObjectives.Site site, bool append)
        {
            var encounter = ActiveEncounter;
            var unit = ActiveSkillUnit;
            if (site == null) return SkillResult.InvalidTarget;
            if (!AcceptsWorldInput || Time.timeScale <= 0 || unit?.SkillOrders == null)
                return ReportObjectiveResult(site.Id, SkillResult.Blocked);
            if (encounter.ResolveObjectiveOrder(site.Id, site.Point) != site || !encounter.ObjectiveVisible(site))
                return ReportObjectiveResult(site.Id, SkillResult.InvalidTarget);

            return unit.SkillOrders.QueuePointContact(site.Point, encounter.ObjectiveContactRange, append,
                Time.timeAsDouble, (point, radius) => TryQueuedMove(unit.Navigation, point, radius, requireContact: true),
                () => encounter.TryObjectiveContact(unit, site), site.Id, result => ReportObjectiveResult(site.Id, result));
        }

        private SkillResult ReportObjectiveResult(string id, SkillResult result)
        {
            ObjectiveInteractionChanged?.Invoke(id, result);
            return result;
        }

        internal event Action<SupplyActionResult, SquadUnit> TargetedSupplyChanged;

        internal void PickupSupply(SupplyCrate crate, bool append)
        {
            if (!IsMapPreview || !AcceptsWorldInput || Time.timeScale <= 0 || crate == null) return;
            var source = ActiveSkillUnit;
            if (source == null)
            {
                TargetedSupplyChanged?.Invoke(SupplyActionResult.SelectOneLivingMember, null);
                return;
            }

            int revision = crate.Revision;
            var rejected = ActiveEncounter.CheckTargetedSupply(source, crate, revision);
            // Shift requests are checked for capacity when they reach the front of the queue.
            if (rejected == null && !append && crate.PickupCapacity(source.Inventory) == 0)
                rejected = SupplyActionResult.InventoryFull;
            if (rejected is { } reason)
            {
                TargetedSupplyChanged?.Invoke(reason, source);
                return;
            }
            source.Inventory.CancelAutomaticRecovery();
            source.SkillOrders.QueueSupply(crate, revision, append, Time.timeAsDouble,
                (point, range) => TryQueuedMove(source.Navigation, point, range, requireContact: crate.RequiresGroundContact),
                () => ActiveEncounter.TakeTargetedSupply(source, crate, revision),
                result => TargetedSupplyChanged?.Invoke(result, source));
        }

        internal void QueueGroundSupplyClear(SupplyCrate crate, bool append)
        {
            var source = ActiveSkillUnit;
            var encounter = ActiveEncounter;
            if (!AcceptsWorldInput || Time.timeScale <= 0 || encounter?.CoreMatch != true ||
                crate == null || source == null) return;

            int revision = crate.Revision;
            if (encounter.CheckTargetedSupply(source, crate, revision) is { } rejected)
            {
                TargetedSupplyChanged?.Invoke(rejected, null);
                return;
            }

            source.Inventory.CancelAutomaticRecovery();
            source.SkillOrders.QueueSupply(crate, revision, append, Time.timeAsDouble,
                (point, range) => TryQueuedMove(source.Navigation, point, range, requireContact: true),
                () => encounter.CompleteGroundSupplyClear(source, crate, revision),
                result => TargetedSupplyChanged?.Invoke(result, null), clearGroundSupply: true);
        }

        internal SkillResult RecoverCorpse(Combatant corpse, bool append)
        {
            var source = ActiveSkillUnit;
            if (!IsMapPreview || !AcceptsWorldInput || source == null || Time.timeScale <= 0)
                return SkillResult.Blocked;
            return source.SkillOrders.QueueRecovery(new SkillTarget(default, corpse), append, Time.timeAsDouble,
                (point, range) => TryQueuedMove(source.Navigation, point, range, requireContact: true),
                target => ActiveEncounter.RecoverCorpseItem(source, target) == SupplyActionResult.ItemsTransferred);
        }

        internal event Action RescueApproachFailed;

        private void ReportRescueApproach(SkillResult result)
        {
            if (result == SkillResult.NoPath) RescueApproachFailed?.Invoke();
        }

        internal SkillResult BoardSelectedRescue(bool append)
        {
            var encounter = ActiveEncounter;
            var evacuation = encounter?.Evacuation;
            if (!IsMapPreview || !AcceptsWorldInput || Time.timeScale <= 0 || evacuation?.CanBoard != true)
                return SkillResult.Blocked;

            var result = SkillResult.Blocked;
            // Boarding deactivates a unit and removes it from the live selection.
            foreach (var unit in new System.Collections.Generic.List<SquadUnit>(selection.Selected))
            {
                if (unit?.SkillOrders == null || unit.Navigation.OccupiedStation?.Kind == InstallationKind.TrainingTankSupport)
                    continue;
                var status = unit.SkillOrders.QueuePointContact(evacuation.VisibleSite.Value, evacuation.BoardingRadius,
                    append, Time.timeAsDouble,
                    (point, radius) => TryQueuedMove(unit.Navigation, point, radius, requireContact: true),
                    () => encounter.BoardRescue(unit), report: ReportRescueApproach);
                if (status != SkillResult.Blocked) result = status;
            }
            return result;
        }

        internal bool CancelSelectedSkills()
        {
            bool cancelled = false;
            foreach (var unit in selection.Selected)
            {
                if (unit?.SkillOrders?.Cancel() != true) continue;
                unit.GetComponent<Combatant>().SetOrder(Order.Stop);
                cancelled = true;
            }
            return cancelled;
        }

        internal bool CancelSelectedActiveInteractions()
        {
            bool cancelled = false;
            foreach (var unit in selection.Selected)
            {
                if (unit?.SkillOrders?.CancelActiveInteraction() != true) continue;
                unit.GetComponent<Combatant>().ApplyOrder(Order.Stop, null);
                cancelled = true;
            }
            return cancelled;
        }

        internal bool CancelSelectedQueuedMoves()
        {
            if (DevelopmentTrainingActive) return CancelSelectedDevelopmentQueuedMoves();
            bool any = false;
            foreach (var unit in selection.Selected)
            {
                var orders = unit?.SkillOrders;
                if (orders == null || orders.Pending == 0) continue;
                if (!orders.HasOnlyQueuedMoves()) return false;
                any = true;
            }

            if (!any || !CancelSelectedSkills()) return false;
            Publish(MoveCommandStatus.QueueCancelled, 0, selection.Selected.Count);
            return true;
        }

        internal MoveCommandResult QueueSelectedMove(Vector3 target) =>
            IsMapPreview && (DevelopmentTrainingActive ? DevelopmentMapOrdersAvailable : AcceptsWorldInput)
                ? MoveFormation(target, queued: true) : default;

        internal static bool IsFacilityApproach(SkillDefinition skill) =>
            skill?.Target == SkillTargetKind.Placement || skill == ClassSkills.InstallationRepair;

        internal static InstallationKind? PlacementKind(SkillDefinition skill) =>
            skill == ClassSkills.EngineerBarricade ? InstallationKind.Barricade :
            skill == ClassSkills.EngineerAirInstallation ? InstallationKind.EngineerAirFacility :
            skill == ClassSkills.EngineerGroundInstallation ? InstallationKind.EngineerGroundFacility :
            skill == ClassSkills.ReconRadar ? InstallationKind.ReconRadar :
            skill?.Id == ClassSkills.SurveyFacilityId ? InstallationKind.SurveyFacility : null;

        private bool TryFacilitySkillApproach(SquadUnit unit, SkillDefinition skill, InstalledStructure site, Vector3 point, float yaw) =>
            skill == ClassSkills.InstallationRepair
                ? site != null && TryInstallationApproach(unit, point, site.Kind, site.transform.eulerAngles.y)
                : TryInstallationApproach(unit, point, PlacementKind(skill), yaw);

        internal bool TryInstallationApproach(SquadUnit unit, Vector3 point, InstallationKind? kind, float yaw,
            Encounter encounter = null)
        {
            encounter ??= ActiveEncounter;
            if (encounter?.PlacementFloors == null || !encounter.SameSupportFloor(unit.transform.position, point)) return false;
            foreach (var sample in encounter.InstallationApproaches(unit.transform.position, point, kind, yaw))
                if (TryQueuedMove(unit.Navigation, sample, 0, requireContact: true,
                    canWorkFrom: candidate => encounter.CanWorkAtInstallation(candidate, point, kind, yaw))) return true;
            return false;
        }

        private bool TryQueuedMove(UnitNavigation navigation, Vector3 target, float range, bool requireContact = false, bool ordinaryTravel = false,
            MapFloorRules movementFloors = null, Func<Vector3, bool> canWorkFrom = null)
        {
            if (!navigation.IsReady) return false;
            var agent = navigation.Agent;
            var path = ordinaryTravel ? navigation.OrdinaryMovePath : new NavMeshPath();
            var filters = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            float snap = settings.MovementSettings.sampleRadius;
            movementFloors ??= FloorRules;
            if (range > 0)
            {
                var toward = navigation.transform.position - target;
                toward.y = 0;
                if (toward.sqrMagnitude < .001f) toward = Vector3.forward;
                // Try points close to the edge first, then the destination if a building obstructs them.
                float offset = Mathf.Max(0, range - (requireContact ? .06f : agent.stoppingDistance + .2f));
                for (int i = 0; i < 8; i++)
                {
                    int step = i == 0 ? 0 : (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                    Vector3 candidate = target + Quaternion.Euler(0, step * 45, 0) * toward.normalized * offset;
                    if (TryCandidate(candidate)) return true;
                }
            }
            return TryCandidate(target);

            bool TryCandidate(Vector3 location) =>
                NavMesh.SamplePosition(location, out var hit, snap, filters) &&
                (movementFloors == null || movementFloors.AllowsMoveSnap(target, hit.position)) &&
                (range <= 0 || (target - hit.position).sqrMagnitude <= range * range) &&
                canWorkFrom?.Invoke(hit.position) != false &&
                (!requireContact || (!NavMesh.Raycast(hit.position, target, out _, filters) &&
                    !Physics.Linecast(hit.position + Vector3.up * .45f, target + Vector3.up * .45f,
                        LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore))) &&
                navigation.TryPlan(hit.position, path) && navigation.TryApply(hit.position, path, fromQueue: true,
                    closeContact: requireContact, ordinaryTravel: ordinaryTravel);
        }
    }
}
