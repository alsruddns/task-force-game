using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum MoveCommandStatus
    {
        Success, NoSelection, InvalidDestination, NoCompletePath, Partial
    }

    public readonly struct MoveCommandResult
    {
        public MoveCommandStatus Status { get; }
        public int MovedCount { get; }
        public int RequestedCount { get; }

        public MoveCommandResult(MoveCommandStatus status, int movedCount, int requestedCount)
        {
            Status = status;
            MovedCount = movedCount;
            RequestedCount = requestedCount;
        }
    }

    public sealed partial class UnitCommand : MonoBehaviour
    {
        [SerializeField] private RtsPrototypeSettings settings;
        [SerializeField] private UnitSelection selection;
        [SerializeField] private Map01Layout mapPreview;

        internal bool IsMapPreview => mapPreview != null;
        internal bool HasMapSettlement => IsMapPreview && settings.enableEvacuation;

        private readonly List<Vector3> candidates = new();
        private readonly List<Vector3> assigned = new();
        private readonly List<PlannedMove> plans = new();

        public MoveCommandResult LastResult { get; private set; }
        public event Action<MoveCommandResult> MoveIssued;
        public event Action StanceChanged;

        private readonly struct PlannedMove
        {
            public readonly UnitNavigation Navigation;
            public readonly Vector3 Target;
            public readonly NavMeshPath Path;

            public PlannedMove(UnitNavigation navigation, Vector3 target, NavMeshPath path)
            {
                Navigation = navigation;
                Target = target;
                Path = path;
            }
        }

        internal GameDisplayOptions Display { get; set; } = new();

        internal MapFloorRules FloorRules { get; private set; }

        internal PlayerMatchSaves PlayerSaves { get; private set; }
        internal void UseIsolatedSaves(string directory) => PlayerSaves = new PlayerMatchSaves(directory);

        private void Awake()
        {
            if (HasMapSettlement)
            {
                bool regular = TraitProfile.RegularProfileAllowed && !Application.isBatchMode;
                Display = GameDisplayOptions.Open(GameDisplayOptions.PreferenceKey, regular, migrateRoster: regular);
                if (regular) PlayerSaves = PlayerMatchSaves.ForPlayer();
            }
            settings.MovementSettings.Validate();
            FloorRules = GetComponent<MapFloorRules>();
        }

        public string TeamName { get; private set; }
        public bool AcceptsWorldInput => encounterStarted && Time.timeScale > 0 && Time.frameCount > deploymentFrame &&
            ActiveEncounter?.WaveDemo?.Status.Phase != WavePhase.Cleared && ActiveEncounter?.MatchEnded != true;
        private bool encounterStarted;
        private int deploymentFrame;

        private void Start()
        {
            Display.ApplyWindow();
            if (!Application.isEditor && (IsMapPreview ? Map01Probe.Requested :
                Array.IndexOf(Environment.GetCommandLineArgs(), "-tfBench") >= 0))
            {
                Deploy(null);
                return;
            }
            gameObject.AddComponent<FormationPanel>().Open(this, settings.formation,
                HasMapSettlement ? settings.formation.maxSquadSize : selection.Units.Count);
        }

        internal TraitProfile ProbeProfile { get; set; }
        internal int FormationCapacity => settings.formation.maxSquadSize;
        private readonly List<Vector3> deploymentPositions = new();

        private bool EnsureDeploymentSlots(int count)
        {
            if (count <= selection.Units.Count) return true;
            if (!HasMapSettlement || count > FormationCapacity || selection.Units.Count == 0) return false;
            var template = selection.Units[0];
            deploymentPositions.Clear();
            for (int index = selection.Units.Count; index < count; index++)
            {
                var target = mapPreview.formationStart + new Vector3((index % 2 - .5f) * 6, 0, index / 2 * 6);
                if (!template.Navigation.TrySpawnPosition(target, 1, out var position)) return false;
                deploymentPositions.Add(position);
            }
            foreach (var position in deploymentPositions)
                selection.Register(template.CreateDeploymentSlot($"map01-squad-{selection.Units.Count + 1:D2}", position));
            return true;
        }

        internal bool Deploy(SquadFormation formation, TraitProfile profile = null,
            WeatherDifficulty difficulty = WeatherDifficulty.Normal)
        {
            if (encounterStarted || restoreAttempted) return false;
            bool isolated = !TraitProfile.RegularProfileAllowed && ProbeProfile is { IsRegularProfile: false };
            var account = isolated ? ProbeProfile : profile;
            if (difficulty != WeatherDifficulty.Normal && (!HasMapSettlement ||
                account?.DifficultyUnlocked(difficulty) != true)) return false;
            if (formation == null && HasMapSettlement)
            {
                formation = new SquadFormation(settings.formation) { TeamName = "Task Force" };
                for (int index = 0; index < selection.Units.Count; index++)
                    if (formation.TryAdd(MatchCoreRules.DefaultRoleId) != FormationIssue.None) break;
                if (formation.Members.Count == 0) return false;
                formation.SetLeader(formation.Members[0]);
            }
            if (formation != null)
            {
                if (formation.ValidateRoster() != FormationIssue.None || !formation.RolesAvailable(account, settings.formation) ||
                    !EnsureDeploymentSlots(formation.Members.Count)) return false;
                TeamName = formation.TeamName.Trim();
                for (int index = selection.Units.Count - 1; index >= 0; index--)
                {
                    var unit = selection.Units[index];
                    if (index < formation.Members.Count)
                    {
                        unit.DeploymentMember = formation.Members[index];
                        if (HasMapSettlement) unit.name = unit.DeploymentMember.Name;
                        unit.IsLeader = unit.DeploymentMember == formation.Leader;
                    }
                    else
                    {
                        selection.Unregister(unit);
                        unit.gameObject.SetActive(false);
                    }
                }
            }
            deploymentFrame = Time.frameCount;
            encounterStarted = true;
            ActiveEncounter = gameObject.AddComponent<Encounter>();
            ActiveEncounter.Begin(selection, settings.combat, settings.progression, settings.vision, settings.supplies,
                settings.infection, FloorRules, coreMatch: IsMapPreview, map: mapPreview,
                enableRoaming: settings.enableRoaming, enableEvacuation: settings.enableEvacuation,
                profile: account, isolatedSettlement: isolated, difficulty: difficulty);
            return true;
        }

        internal Encounter ActiveEncounter { get; private set; }
        internal WaveSettings WaveDemoSettings => settings.waveDemo;

        internal bool StartWaveDemo() =>
            !IsMapPreview && AcceptsWorldInput && ActiveEncounter.StartWaveDemo(WaveDemoSettings);

        internal SurvivalSettings SurvivalDemoSettings => settings.survival;

        internal bool StartSurvival(bool useDemoTime = false) =>
            !IsMapPreview && AcceptsWorldInput && ActiveEncounter.StartWaveDemo(WaveDemoSettings, SurvivalDemoSettings, useDemoTime);

        internal string TreatmentId => settings.supplies?.treatment?.id;
        internal string InfectionCureId => settings.supplies?.infectionCure?.id;

        internal SupplyActionResult TakeNearbySupply() =>
            TryGetSingleLivingMember(out var unit, out _) ? ActiveEncounter.TakeNearbySupply(unit)
                : SupplyActionResult.SelectOneLivingMember;

        internal bool CancelSelectedTreatment()
        {
            bool cancelled = false;
            foreach (var unit in selection.Selected)
            {
                cancelled |= unit.Inventory?.CancelUse() == true;
                if (unit.TryGetComponent<Combatant>(out var actor))
                {
                    cancelled |= actor.CancelMagazineAction();
                    cancelled |= ActiveEncounter?.CancelInstallationOrder(actor) == true;
                }
            }
            return cancelled;
        }

        internal event System.Action<SquadUnit, int, ItemInstance> ItemAimRequested;

        internal SupplyActionResult UseInventorySlot(int slot)
        {
            if (!IsMapPreview || !TryGetSingleLivingMember(out var unit, out var actor) || unit.Inventory == null)
                return SupplyActionResult.SelectOneLivingMember;
            if (unit.HasExtracted) return SupplyActionResult.ActionBlocked;
            var result = unit.Inventory.UseSlot(actor, slot);
            if (result == SupplyActionResult.AimItem) ItemAimRequested?.Invoke(unit, slot, unit.Inventory.At(slot));
            return result;
        }

        internal SupplyActionResult PlaceInventoryFlare(SquadUnit source, int slot, ItemInstance item, Vector3 point, float yaw = 0)
        {
            if (!AcceptsWorldInput || !TryGetInvestmentTarget(source, out var actor))
                return SupplyActionResult.SelectOneLivingMember;
            if (item?.Definition.Installation.HasValue == true)
                return ActiveEncounter.BeginItemInstallation(actor, slot, item, point, yaw, Time.timeAsDouble)
                    ? SupplyActionResult.Installing : SupplyActionResult.ItemUnavailable;
            return source.Inventory.TryUsePointItem(actor, slot, item, definition => ActiveEncounter.PlaceItemFlare(source.transform.position, point, definition))
                ? SupplyActionResult.ItemApplied : SupplyActionResult.ItemUnavailable;
        }

        internal SupplyActionResult DetachPart(SquadUnit source, PartClass part) =>
            TryGetInvestmentTarget(source, out var actor) ? source.Inventory.DetachPart(actor, part) :
                SupplyActionResult.SelectOneLivingMember;

        internal IReadOnlyList<SquadUnit> SquadMembers => selection.Units;

        internal SupplyActionResult TransferInventory(SquadUnit source, SquadUnit target, int slot, int quantity) =>
            IsMapPreview && TryGetSingleLivingMember(out var selected, out _) && selected == source
                ? ActiveEncounter.TransferInventory(source, target, slot, quantity) : SupplyActionResult.SelectOneLivingMember;

        internal SupplyActionResult DropInventory(SquadUnit source, int slot, int quantity) =>
            IsMapPreview && TryGetSingleLivingMember(out var selected, out _) && selected == source
                ? ActiveEncounter.DropInventory(source, slot, quantity) : SupplyActionResult.SelectOneLivingMember;

        internal SupplyActionResult MoveInventory(SquadUnit source, int slot, int targetSlot, int quantity)
        {
            if (!IsMapPreview || !TryGetSingleLivingMember(out var selected, out var actor) || selected != source)
                return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked || source.HasExtracted) return SupplyActionResult.ActionBlocked;
            if (targetSlot == UnitInventory.PrimarySlot && quantity == 1 && source.Inventory.At(slot)?.Definition.Kind == ItemKind.Part)
                return source.Inventory.UseSlot(actor, slot);
            return source.Inventory.MoveGeneral(slot, targetSlot, quantity) ? SupplyActionResult.ItemsTransferred :
                SupplyActionResult.TransferUnavailable;
        }

        internal SupplyActionResult SortInventory()
        {
            if (!IsMapPreview || !TryGetSingleLivingMember(out var unit, out var actor))
                return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked || unit.HasExtracted) return SupplyActionResult.ActionBlocked;
            return unit.Inventory.SortGeneral() ? SupplyActionResult.InventorySorted : SupplyActionResult.TransferUnavailable;
        }

        internal SupplyActionResult DropEquipment(int slot) =>
            IsMapPreview && TryGetSingleLivingMember(out var unit, out _)
                ? ActiveEncounter.DropEquipment(unit, slot) : SupplyActionResult.SelectOneLivingMember;

        internal SupplyActionResult UseTreatment() => UseSupply(TreatmentId);
        internal SupplyActionResult UseInfectionCure() => UseSupply(InfectionCureId);

        private SupplyActionResult UseSupply(string itemId) =>
            TryGetSingleLivingMember(out var unit, out var actor) && unit.Inventory != null
                ? unit.Inventory.UseItem(actor, itemId) : SupplyActionResult.SelectOneLivingMember;

        internal bool TryGetInvestmentTarget(SquadUnit expected, out Combatant actor)
        {
            actor = null;
            return IsMapPreview && TryGetSingleLivingMember(out var unit, out actor) &&
                unit == expected && !unit.HasExtracted;
        }

        internal InvestmentResult InvestAttribute(SquadUnit expected, GrowthAttribute attribute, int rank)
        {
            if (!TryGetInvestmentTarget(expected, out var actor)) return InvestmentResult.Inactive;
            var result = actor.InvestAttribute(attribute, rank);
            if (result == InvestmentResult.Applied) expected.AutoGrowth?.RecordManual(false, (int)attribute);
            return result;
        }

        internal InvestmentResult InvestSkill(SquadUnit expected, GrowthSkill skill, int rank)
        {
            if (!TryGetInvestmentTarget(expected, out var actor)) return InvestmentResult.Inactive;
            var result = actor.InvestSkill(skill, rank);
            if (result == InvestmentResult.Applied) expected.AutoGrowth?.RecordManual(true, (int)skill);
            return result;
        }

        private bool TryGetSingleLivingMember(out SquadUnit unit, out Combatant actor)
        {
            unit = null;
            actor = null;
            if (!AcceptsWorldInput || selection.Selected.Count != 1) return false;
            unit = selection.Selected[0];
            return unit != null && unit.TryGetComponent(out actor) && actor.Alive;
        }

        internal void ToggleProneSelected()
        {
            bool changed = false;
            foreach (var unit in selection.Selected)
                if (unit.TryGetComponent<Combatant>(out var actor))
                    changed |= actor.ToggleProne();
            if (changed) StanceChanged?.Invoke();
        }

        internal void ToggleSprintSelected()
        {
            foreach (var unit in selection.Selected)
                if (unit.TryGetComponent<Combatant>(out var actor))
                    actor.ToggleSprint();
        }

        public void Issue(Order order, Combatant target = null)
        {
            if (ActiveEncounter?.MatchEnded == true) return;
            foreach (var unit in selection.Selected)
                unit.GetComponent<Combatant>().SetOrder(order, target);
        }

        public MoveCommandResult RejectInvalidDestination()
        {
            CancelSelectedSkills();
            int count = selection.Selected.Count;
            return Publish(count == 0 ? MoveCommandStatus.NoSelection : MoveCommandStatus.InvalidDestination, 0, count);
        }

        public MoveCommandResult MoveSelected(Vector3 target)
        {
            IReadOnlyList<SquadUnit> units = selection.Selected;
            int count = units.Count;
            if (ActiveEncounter?.MatchEnded == true) return Publish(MoveCommandStatus.InvalidDestination, 0, count);
            if (count == 0)
                return Publish(MoveCommandStatus.NoSelection, 0, 0);

            CancelSelectedSkills();
            RtsPrototypeSettings.MovementConfiguration config = settings.MovementSettings;
            if (!units[0].Navigation.IsReady)
                return Publish(MoveCommandStatus.NoCompletePath, 0, count);

            NavMeshAgent first = units[0].Navigation.Agent;
            NavMeshQueryFilter filter = new() { agentTypeID = first.agentTypeID, areaMask = first.areaMask };
            if (!NavMesh.SamplePosition(target, out NavMeshHit center, config.sampleRadius, filter) ||
                (FloorRules != null && !FloorRules.AllowsMoveSnap(target, center.position)))
                return Publish(MoveCommandStatus.InvalidDestination, 0, count);

            FormationLayout.FillCandidates(center.position, count, config.formationSpacing, config.extraSearchRings, candidates);
            assigned.Clear();
            plans.Clear();

            // Plan every route before applying a valid group order.
            foreach (SquadUnit unit in units)
            {
                if (unit != null && unit.Navigation.ActionBlocked) continue;
                if (unit == null || !TryPlanUnit(unit.Navigation, config))
                {
                    plans.Clear();
                    return Publish(MoveCommandStatus.NoCompletePath, 0, count);
                }
            }

            if (plans.Count == 0) return Publish(MoveCommandStatus.NoCompletePath, 0, count);
            int moved = 0;
            foreach (PlannedMove plan in plans)
            {
                if (plan.Navigation.TryApply(plan.Target, plan.Path))
                    moved++;
            }

            plans.Clear();
            return Publish(moved == count ? MoveCommandStatus.Success : MoveCommandStatus.Partial, moved, count);
        }

        private bool TryPlanUnit(UnitNavigation navigation, RtsPrototypeSettings.MovementConfiguration config)
        {
            if (!navigation.IsReady)
                return false;

            NavMeshAgent agent = navigation.Agent;
            NavMeshQueryFilter filter = new() { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            NavMeshPath path = new();
            foreach (Vector3 candidate in candidates)
            {
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, config.sampleRadius, filter) ||
                    (FloorRules != null && !FloorRules.AllowsMoveSnap(candidate, hit.position)) ||
                    !FormationLayout.IsSeparated(hit.position, assigned, config.minimumSeparation) ||
                    !navigation.TryPlan(hit.position, path))
                    continue;

                assigned.Add(hit.position);
                plans.Add(new PlannedMove(navigation, hit.position, path));
                return true;
            }

            return false;
        }

        private MoveCommandResult Publish(MoveCommandStatus status, int moved, int requested)
        {
            LastResult = new MoveCommandResult(status, moved, requested);
            MoveIssued?.Invoke(LastResult);
            return LastResult;
        }
    }
}
