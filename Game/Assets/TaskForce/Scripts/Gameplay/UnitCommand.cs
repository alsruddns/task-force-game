using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum MoveCommandStatus
    {
        Success, NoSelection, InvalidDestination, NoCompletePath, Partial, QueueCancelled, NoWalkableFloor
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
        internal Map01Layout MinimapLayout => mapPreview;
#if TF_INTERNAL_QA
        internal static bool QaRolePreviewRequested { get; } =
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQaAllRoles") >= 0;
#else
        internal static bool QaRolePreviewRequested => false;
#endif
#if UNITY_EDITOR || TF_INTERNAL_QA
        private static bool DevelopmentQaRequested => DevelopmentRosterPanel.Requested(Environment.GetCommandLineArgs());
        private static bool ExpandedDevelopmentQaRequested => DevelopmentRosterPanel.ExpandedRequested(Environment.GetCommandLineArgs());
#else
        private static bool DevelopmentQaRequested => false;
        private static bool ExpandedDevelopmentQaRequested => false;
#endif
        internal bool QaRolePreview => HasMapSettlement && QaRolePreviewRequested && !TraitProfile.RegularProfileAllowed;
        internal bool HasMapSettlement => IsMapPreview && settings.enableEvacuation;
        internal MapEvacuationSettings SandboxTimeline => mapPreview?.evacuation;

        private readonly List<Vector3> candidates = new();
        private readonly List<Vector3> assigned = new();
        private readonly List<PlannedMove> plans = new();

        public MoveCommandResult LastResult { get; private set; }
        public event Action<MoveCommandResult> MoveIssued;
        public event Action StanceChanged;

        private readonly struct PlannedMove
        {
            public readonly SquadUnit Unit;
            public readonly Vector3 Target;
            public readonly NavMeshPath Path;

            public PlannedMove(SquadUnit unit, Vector3 target, NavMeshPath path)
            {
                Unit = unit;
                Target = target;
                Path = path;
            }
        }

        internal GameDisplayOptions Display { get; set; } = new();

        internal MapFloorRules FloorRules { get; private set; }

        internal PlayerMatchSaves PlayerSaves { get; private set; }
        private static bool openMap01RosterTest;
        internal static string Map01RosterTestDirectoryOverride { get; set; }
        internal static string Map01RosterTestShortcutPreferenceOverride { get; set; }
        internal static string Map01RosterTestHudPreferenceOverride { get; set; }
        internal bool Map01RosterTestAvailable => Application.isEditor && HasMapSettlement && !QaRolePreview &&
            !DevelopmentQaRequested;
        internal bool Map01RosterTest { get; private set; }
        internal static bool PackagedMap01RosterTest =>
#if TF_MAP01_ROSTER_BUILD
            true;
#else
            false;
#endif

        internal static bool AllowsIsolatedRosterRuntime => Application.isEditor || PackagedMap01RosterTest;

        internal static void SelectMap01RosterTest(bool test) => openMap01RosterTest = Application.isEditor && test;
        private bool scheduledLootQa, scheduledGearQa, scheduledSeatQa;
        internal void UseIsolatedSaves(string directory, bool scheduledLootQa = false, bool scheduledGearQa = false,
            bool scheduledSeatQa = false)
        {
            if (scheduledLootQa && !Application.isBatchMode)
                throw new System.InvalidOperationException("Scheduled loot QA requires an isolated batch session.");
            this.scheduledLootQa = scheduledLootQa;
            this.scheduledGearQa = scheduledLootQa && scheduledGearQa;
            this.scheduledSeatQa = scheduledLootQa && scheduledSeatQa;
            PlayerSaves = new PlayerMatchSaves(directory);
        }

        private void Awake()
        {
            Map01RosterTest = (PackagedMap01RosterTest && HasMapSettlement) || (Map01RosterTestAvailable && openMap01RosterTest);
            if (HasMapSettlement && !DevelopmentQaRequested)
            {
                bool regular = !Map01RosterTest && TraitProfile.RegularProfileAllowed && !Application.isBatchMode;
                Display = GameDisplayOptions.Open(GameDisplayOptions.PreferenceKey, regular, migrateRoster: regular);
                if (Map01RosterTest)
                {
                    string directory = Map01RosterTestDirectoryOverride ?? System.IO.Path.Combine(
                        Application.persistentDataPath, "MatchSlots", "Map01RosterTest");
                    PlayerSaves = new PlayerMatchSaves(directory, isolatedRoster: true);
                    string shortcutKey = Map01RosterTestShortcutPreferenceOverride ??
                        (!Application.isBatchMode ? GameDisplayOptions.IsolatedShortcutsKey : null);
                    if (shortcutKey != null) Display.UseShortcutPreferences(shortcutKey);
                    string hudKey = Map01RosterTestHudPreferenceOverride ??
                        (!Application.isBatchMode ? GameDisplayOptions.IsolatedHudKey : null);
                    if (hudKey != null) Display.UseIsolatedHudPreferences(hudKey);
                }
                else if (regular) PlayerSaves = PlayerMatchSaves.ForPlayer();
            }
            settings.MovementSettings.Validate();
            FloorRules = GetComponent<MapFloorRules>();
        }

        public string TeamName { get; private set; }
        internal string RetryRoster { get; private set; }
        public bool AcceptsWorldInput => encounterStarted && Time.timeScale > 0 && Time.frameCount > deploymentFrame &&
            ActiveEncounter?.WaveDemo?.Status.Phase != WavePhase.Cleared && ActiveEncounter?.MatchEnded != true;
        private bool encounterStarted;
        private int deploymentFrame;

        private void Start()
        {
            if (DevelopmentQaRequested)
            {
                OpenDevelopmentRoster();
                return;
            }
            Display.ApplyWindow();
            InitializeSceneLighting();
            if (HasMapSettlement && TraitProfile.RegularProfileAllowed) Display.BindGraphics(GameGraphicsRuntime.Apply);
            if (!Application.isEditor && (IsMapPreview ? Map01Probe.Requested :
                Array.IndexOf(Environment.GetCommandLineArgs(), "-tfBench") >= 0))
            {
                Deploy(null);
                return;
            }
            var catalog = Map01RosterTest ? DevelopmentRoster.FormationCatalog(settings.formation,
                expandedRoster: true, testSelection: true) : settings.formation;
            gameObject.AddComponent<FormationPanel>().Open(this, catalog,
                HasMapSettlement ? catalog.maxSquadSize : selection.Units.Count);
        }

        internal TraitProfile ProbeProfile { get; set; }
        internal int FormationCapacity => settings.formation.maxSquadSize;
        private readonly List<Vector3> deploymentPositions = new();

        private bool EnsureDeploymentSlots(int count)
        {
            if (count <= selection.Units.Count) return true;
            if ((!HasMapSettlement && !HasDevelopmentMap) || count > FormationCapacity || selection.Units.Count == 0) return false;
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
            if (DevelopmentMode || encounterStarted || restoreAttempted || SandboxMember != null) return false;
            if (Map01RosterTest)
            {
                if (!CanUseIsolatedRoleRoster(profile) || difficulty != WeatherDifficulty.Normal ||
                    formation == null || formation.ValidateRoster() != FormationIssue.None ||
                    formation.Members.Any(member => settings.formation.FindRole(member.RoleId) == null &&
                        MatchCoreRules.FindPreReleaseRole(member.RoleId)?.ApprovedBaseStats.HasValue != true) ||
                    formation.Members.Any(member => !CanEquipIsolatedTrait(member.TraitAt(0), member.RoleId) ||
                        !CanEquipIsolatedTrait(member.TraitAt(1), member.RoleId)) ||
                    !EnsureDeploymentSlots(formation.Members.Count)) return false;
                AssignDeployment(formation.Members, formation.Leader, formation.TeamName.Trim());
                return BeginDeployment(profile, isolated: true, difficulty: difficulty, isolatedRoster: true);
            }
            bool isolated = !QaRolePreview && !TraitProfile.RegularProfileAllowed && ProbeProfile is { IsRegularProfile: false };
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
                if (formation.ValidateRoster() != FormationIssue.None || !formation.RolesAvailable(account, settings.formation, QaRolePreview) ||
                    !EnsureDeploymentSlots(formation.Members.Count)) return false;
                AssignDeployment(formation.Members, formation.Leader, formation.TeamName.Trim());
            }
            return BeginDeployment(account, isolated, difficulty);
        }

        internal bool DeployIsolatedRoleRoster(IReadOnlyList<string> roles, int leaderIndex, TraitProfile profile,
            IReadOnlyList<(CommonTrait First, CommonTrait Second)> loadouts = null)
        {
            if (!CanUseIsolatedRoleRoster(profile) || DevelopmentMode || encounterStarted || restoreAttempted || SandboxMember != null ||
                roles == null || roles.Count is < 1 or > 8 || (uint)leaderIndex >= roles.Count ||
                (loadouts != null && loadouts.Count != roles.Count)) return false;
            var members = new List<SquadFormation.Member>(roles.Count);
            for (int index = 0; index < roles.Count; index++)
            {
                string id = roles[index];
                if (string.IsNullOrEmpty(id)) return false;
                var normal = settings.formation.FindRole(id);
                var design = MatchCoreRules.FindPreReleaseRole(id);
                if (normal == null && design?.ApprovedBaseStats.HasValue != true) return false;
                var member = normal != null ? new SquadFormation.Member(index + 1, normal, developmentTraits: true)
                    : new SquadFormation.Member(index + 1, id, design.English, Rank.Unspecified, developmentTraits: true);
                if (loadouts != null)
                {
                    var (first, second) = loadouts[index];
                    if (!CanEquipIsolatedTrait(first, id) || !CanEquipIsolatedTrait(second, id) || !member.TrySetTraitSelection(0, first) ||
                        !member.TrySetTraitSelection(1, second)) return false;
                }
                member.SetDefaultName($"Fixture {index + 1}");
                members.Add(member);
            }

            if (!EnsureDeploymentSlots(members.Count)) return false;
            AssignDeployment(members, members[leaderIndex], "Map01 isolated roster");
            bool started = BeginDeployment(profile, isolated: true, difficulty: WeatherDifficulty.Normal, isolatedRoster: true);
            if (started) GetComponent<FormationPanel>()?.CloseDeploymentPanel();
            return started;
        }

        internal static bool CanEquipIsolatedTrait(CommonTrait trait, string role) =>
            trait == CommonTrait.None || (CommonTraits.IsIsolatedMatchTrait(trait) &&
                (trait != CommonTrait.LuckyDraw || LuckyDrawReward.UnavailableReason(role) == null));

        private bool CanUseIsolatedRoleRoster(TraitProfile profile) =>
            AllowsIsolatedRosterRuntime && HasMapSettlement && profile is { IsRegularProfile: false };

        private void AssignDeployment(IReadOnlyList<SquadFormation.Member> members, SquadFormation.Member leader, string name)
        {
            TeamName = name;
            if (HasMapSettlement) RetryRoster = SquadGrowthPreset.Encode(name, members, leader);
            for (int index = selection.Units.Count - 1; index >= 0; index--)
            {
                var unit = selection.Units[index];
                if (index < members.Count)
                {
                    unit.DeploymentMember = members[index];
                    if (HasMapSettlement) unit.name = unit.DeploymentMember.Name;
                    unit.IsLeader = unit.DeploymentMember == leader;
                }
                else
                {
                    selection.Unregister(unit);
                    unit.gameObject.SetActive(false);
                }
            }
        }

        private bool BeginDeployment(TraitProfile account, bool isolated, WeatherDifficulty difficulty, bool isolatedRoster = false)
        {
            deploymentFrame = Time.frameCount;
            encounterStarted = true;
            ActiveEncounter = gameObject.AddComponent<Encounter>();
            ActiveEncounter.Begin(selection, settings.combat, settings.progression, settings.vision, settings.supplies,
                settings.infection, IsMapPreview ? settings.MovementSettings.MapStamina : settings.MovementSettings.Stamina,
                FloorRules, coreMatch: IsMapPreview, map: mapPreview,
                enableRoaming: settings.enableRoaming, enableEvacuation: settings.enableEvacuation,
                profile: account, isolatedSettlement: isolated, difficulty: difficulty, scheduledLootQa: scheduledLootQa,
                scheduledGearQa: scheduledGearQa, scheduledSeatQa: scheduledSeatQa, isolatedRoleRoster: isolatedRoster);
            if (HasMapSettlement || FloorRules != null)
                ActiveEncounter.BindExplorationCamera(GetComponent<RtsInputController>()?.CameraController?.ViewCamera);
            if (HasMapSettlement) ActiveEncounter.AttachEncyclopedia(account, settings.supplies);
            if (ActiveEncounter.IsProductionSurvival && Display.MatchSpeed != 1f)
                ApplyMatchSpeed(Time.timeScale);
            return true;
        }

        internal (SupplySettings Supplies, CombatArmor Armor) EncyclopediaEquipment =>
            (settings.supplies, settings.combat.coreStartingArmor);
        internal FacilityRetrievalPolicy DisplayedFacilityRetrieval => ActiveEncounter?.FacilityRetrieval ??
            (DevelopmentTrainingActive ? trainingRoster.FacilityRetrieval : FacilityRetrievalPolicy.Read(mapPreview));

        internal FarmTierPolicy? EncyclopediaFarmTiers => ActiveEncounter?.ScheduledLoot?.TierPolicy ??
            ActiveEncounter?.Farming?.TierPolicy ?? trainingRoster?.SupplySchedule?.TierPolicy ?? mapPreview?.farming?.TierPolicy;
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
            bool cancelled = CancelManualAid();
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
            if (scheduledGearQa && unit.Inventory.At(slot)?.Definition.CanMountInDisplaySlot == true)
                return SupplyActionResult.ItemUnavailable;
            var result = unit.Inventory.UseSlot(actor, slot, replaceAutomaticRecovery: true);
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
            return source.Inventory.TryUsePointItem(actor, slot, item, definition => definition.Effect == ItemEffect.SmokeArea
                       ? ActiveEncounter.PlaceInventorySmoke(actor, point, definition, Time.timeAsDouble)
                       : ActiveEncounter.PlaceInventoryLight(source.transform.position, point, definition))
                ? SupplyActionResult.ItemApplied : SupplyActionResult.ItemUnavailable;
        }

        internal SupplyActionResult DetachPart(SquadUnit source, PartClass part) =>
            TryGetInvestmentTarget(source, out var actor) ? source.Inventory.DetachPart(actor, part) :
                SupplyActionResult.SelectOneLivingMember;

        internal IReadOnlyList<SquadUnit> SquadMembers => selection.Units;

        internal SupplyActionResult TransferInventory(SquadUnit source, SquadUnit target, int slot, int quantity) =>
            IsMapPreview && TryGetSingleLivingMember(out var selected, out _) && selected == source
                ? ActiveEncounter.TransferInventory(source, target, slot, quantity) : SupplyActionResult.SelectOneLivingMember;

        internal SupplyActionResult DropInventory(SquadUnit source, int slot, int quantity, Vector3? point = null) =>
            IsMapPreview && TryGetSingleLivingMember(out var selected, out _) && selected == source
                ? ActiveEncounter.DropInventory(source, slot, quantity, point) : SupplyActionResult.SelectOneLivingMember;

        internal SupplyActionResult MoveInventory(SquadUnit source, int slot, int targetSlot, int quantity)
        {
            if (!IsMapPreview || !TryGetSingleLivingMember(out var selected, out var actor) || selected != source)
                return SupplyActionResult.SelectOneLivingMember;
            if (actor.ActionBlocked || source.HasExtracted) return SupplyActionResult.ActionBlocked;
            if (slot == UnitInventory.PrimarySlot && quantity == 1 && source.Inventory.DisplayEquipment != null)
                return source.Inventory.ReturnDisplayEquipment(targetSlot);
            if (targetSlot == UnitInventory.PrimarySlot && quantity == 1 && source.Inventory.At(slot)?.Definition is ItemDefinition item &&
                (item.Kind == ItemKind.Part || (item.CanMountInDisplaySlot && !scheduledGearQa)))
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

        private SupplyActionResult UseSupply(string itemId)
        {
            if (!TryGetSingleLivingMember(out var unit, out var actor) || unit.Inventory == null)
                return SupplyActionResult.SelectOneLivingMember;
            return unit.Inventory.UseItem(actor, itemId);
        }

        internal bool TryGetInvestmentTarget(SquadUnit expected, out Combatant actor)
        {
            actor = null;
            return IsMapPreview && TryGetSingleLivingMember(out var unit, out actor) &&
                unit == expected && !unit.HasExtracted;
        }

        internal bool CanCopyAutomaticRecovery(SquadUnit source, SquadUnit target)
        {
            string role = source != null ? source.DeploymentMember?.RoleId : null;
            return AcceptsWorldInput && ActiveEncounter?.IsProductionSurvival == true && !QaRolePreview &&
                TryGetInvestmentTarget(source, out _) && !string.IsNullOrEmpty(role) &&
                target != null && target != source && !target.HasExtracted && SquadMembers.Contains(target) &&
                target.DeploymentMember?.RoleId == role &&
                target.TryGetComponent<Combatant>(out var actor) && actor.Alive;
        }

        internal bool CopyAutomaticRecovery(SquadUnit source, SquadUnit target)
        {
            if (!CanCopyAutomaticRecovery(source, target)) return false;
            target.AutomaticRecoveryItems = source.AutomaticRecoveryItems;
            return true;
        }

        internal InvestmentResult InvestAttribute(SquadUnit expected, GrowthAttribute attribute, int rank)
        {
            if (!TryGetInvestmentTarget(expected, out var actor)) return InvestmentResult.Inactive;
            var result = actor.InvestAttribute(attribute, rank);
            if (result == InvestmentResult.Applied) expected.AutoGrowth?.RecordManual(false, (int)attribute);
            return result;
        }

        internal InvestmentResult CheckSkillInvestment(SquadUnit expected, GrowthSkill skill, int rank) =>
            TryGetInvestmentTarget(expected, out var actor)
                ? actor.CheckSkillInvestment(skill, rank) : InvestmentResult.Inactive;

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

        internal string TogglePassageDoor(EnvironmentPart part)
        {
            if (ActiveEncounter?.HasPassage(part) != true) return null;
            if (!TryGetSingleLivingMember(out var member, out _) || member.HasExtracted)
                return "PassageSelectOne";
            Vector3 doorway = part.transform.position;
            Vector3 from = member.transform.position;
            const float reach = UnitInventory.TransferDistance;
            var floors = ActiveEncounter.PlacementFloors;
            if (floors == null || floors.FloorAt(from) != floors.FloorAt(doorway) ||
                (from - doorway).sqrMagnitude > reach * reach)
                return "PassageOutOfReach";
            if (!part.TrySetPassageClosed(!part.PassageClosed)) return "PassageOccupied";
            ActiveEncounter.InvalidateExplorationShade();
            return part.PassageClosed ? "PassageClosed" : "PassageOpened";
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
            if (DevelopmentMode || ActiveEncounter?.MatchEnded == true) return;
            foreach (var unit in selection.Selected)
                if (unit.Navigation.TankSeat == null || order == Order.Stop)
                    unit.GetComponent<Combatant>().ApplyOrder(order, target, replaceSkillOrders: true, playerIssued: true);
        }

        public MoveCommandResult RejectInvalidDestination()
        {
            int count = selection.Selected.Count;
            return Publish(count == 0 ? MoveCommandStatus.NoSelection : MoveCommandStatus.InvalidDestination, 0, count);
        }

        public MoveCommandResult MoveSelected(Vector3 target) => MoveFormation(target, queued: false);

        private double nextAutomaticPickupScan;

        private void LateUpdate()
        {
            ApplySceneLighting();
            var encounter = ActiveEncounter;
            double now = Time.timeAsDouble;
            if (DevelopmentTrainingActive)
            {
                ScanDevelopmentAutomaticPickup(now);
                return;
            }
            if (now < nextAutomaticPickupScan || !AcceptsWorldInput ||
                encounter?.IsProductionSurvival != true || QaRolePreview ||
                GetComponent<FormationPanel>()?.BlocksWorldInput == true) return;
            nextAutomaticPickupScan = now + .12;
            foreach (var unit in selection.Selected)
            {
                uint allowed = PickupPreference(unit).Allowed;
                var orders = unit.SkillOrders;
                if (allowed == 0 || !unit.Navigation.CanCollectAlongRoute ||
                    orders == null || orders.HandledManualOrderThisFrame ||
                    (orders.Pending != 0 && !orders.HasOnlyQueuedMoves())) continue;
                encounter.CollectAlongRoute(unit, allowed);
            }
        }

        internal AutomaticPickupPreference PickupPreference(SquadUnit unit)
        {
            if (DevelopmentTrainingActive)
                return trainingRoster.StateFor(unit?.DeploymentMember)?.AutomaticPickup ?? default;
            if (unit == null) return default;
            // Older profiles can carry an explicit shared preference until a member overrides it.
            return unit.AutomaticPickup.configured ? unit.AutomaticPickup :
                AutomaticPickupPreference.Create(Display.AutomaticPickupEnabled, Display.AutomaticPickupItems);
        }

        internal bool CancelSelectedAutomaticPickup()
        {
            bool cancelled = false;
            foreach (var unit in selection.Selected)
                if (PickupPreference(unit).Allowed != 0) cancelled |= unit.Navigation.CancelAutomaticPickupTravel();
            return cancelled;
        }

        private MoveCommandResult MoveFormation(Vector3 target, bool queued)
        {
            IReadOnlyList<SquadUnit> units = selection.Selected;
            int count = units.Count;
            if (ActiveEncounter?.MatchEnded == true || DevelopmentTrainingPaused)
                return Publish(MoveCommandStatus.InvalidDestination, 0, count);
            if (count == 0)
                return Publish(MoveCommandStatus.NoSelection, 0, 0);

            // TryApply replaces orders only after the new path has been accepted.
            RtsPrototypeSettings.MovementConfiguration config = settings.MovementSettings;
            if (!units[0].Navigation.IsReady)
                return Publish(MoveCommandStatus.NoCompletePath, 0, count);

            if (!units[0].Navigation.TrySpawnPosition(target, config.sampleRadius, out var center))
                return Publish(FloorRules != null && mapPreview.Bounds.Contains(MapRoute.Flat(target))
                    ? MoveCommandStatus.NoWalkableFloor : MoveCommandStatus.InvalidDestination, 0, count);
            if (FloorRules != null && !FloorRules.AllowsMoveSnap(target, center))
                return Publish(MoveCommandStatus.NoWalkableFloor, 0, count);

            FormationLayout.FillCandidates(center, count, config.formationSpacing, config.extraSearchRings, candidates);
            assigned.Clear();
            plans.Clear();

            // Reserve distinct landing slots for the whole group. Queued routes are planned
            // from the eventual start position when their turn comes.
            foreach (SquadUnit unit in units)
            {
                if (unit != null && (unit.Navigation.ActionBlocked || (queued && unit.HasExtracted))) continue;
                if (unit == null || !TryPlanUnit(unit, config, queued))
                {
                    plans.Clear();
                    return Publish(MoveCommandStatus.NoCompletePath, 0, count);
                }
            }

            if (plans.Count == 0) return Publish(MoveCommandStatus.NoCompletePath, 0, count);
            int moved = 0;
            foreach (PlannedMove plan in plans)
            {
                var navigation = plan.Unit.Navigation;
                if (queued)
                {
                    plan.Unit.Inventory?.CancelAutomaticRecovery();
                    if (DevelopmentTrainingActive) trainingRoster.StateFor(plan.Unit.DeploymentMember).QueuedMoves.Enqueue(plan.Target);
                    else plan.Unit.SkillOrders.QueueMove(plan.Target, (point, range) => TryQueuedMove(navigation, point, range, ordinaryTravel: true));
                    moved++;
                }
                else if (navigation.TryApply(plan.Target, plan.Path, fromQueue: false, ordinaryTravel: true))
                {
                    moved++;
                    if (DevelopmentTrainingActive) OnDevelopmentMovementAccepted(plan.Unit);
                }
            }

            plans.Clear();
            var status = moved == count ? MoveCommandStatus.Success :
                moved == 0 ? MoveCommandStatus.NoCompletePath : MoveCommandStatus.Partial;
            return Publish(status, moved, count);
        }

        private bool TryPlanUnit(SquadUnit unit, RtsPrototypeSettings.MovementConfiguration config, bool queued)
        {
            var navigation = unit.Navigation;
            if (!navigation.IsReady || (queued && !DevelopmentTrainingActive && unit.SkillOrders == null)) return false;

            NavMeshPath path = queued ? null : navigation.OrdinaryMovePath;
            foreach (Vector3 candidate in candidates)
            {
                if (!navigation.TrySpawnPosition(candidate, config.sampleRadius, out var slot) ||
                    (navigation.TankSeat != null && !navigation.TankSeat.AllowsTankWalkPoint(slot)) ||
                    (FloorRules != null && !FloorRules.AllowsMoveSnap(candidate, slot)) ||
                    !FormationLayout.IsSeparated(slot, assigned, config.minimumSeparation) ||
                    (!queued && !navigation.TryPlan(slot, path)))
                    continue;

                assigned.Add(slot);
                plans.Add(new PlannedMove(unit, slot, path));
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
