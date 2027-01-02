using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentTrainingCheckpoint
    {
        internal const string Format = "qa16-training:18";
        internal string Kind = Format, TeamName;
        internal int Leader, Inspected;
        internal DevelopmentMemberSnapshot[] Members;
        internal int[] Selected;
        [System.Runtime.Serialization.OptionalField] internal SquadGroupCheckpoint[] Groups;
        internal SupplyCheckpoint[] Supplies, FixedSupplies, ScheduledSupplies, DroppedGear;
        internal DevelopmentSupplyScheduleCheckpoint SupplySchedule;
        internal InventorySlotCheckpoint[] Locker;
        internal Vector3? LockerPoint;
        internal RevealCheckpoint[] Reveals;
        internal DevelopmentBurnExerciseCheckpoint BurnExercise;
        internal DevelopmentBioExerciseCheckpoint BioExercises;
        internal DevelopmentEnvironmentCheckpoint Environment;
        internal DevelopmentExpeditionCheckpoint Expedition;
        internal EnvironmentPartCheckpoint[] EnvironmentParts;
        [System.Runtime.Serialization.OptionalField] internal bool IncludesPassageStates;
        internal DevelopmentInstallationSnapshot[] Installations;
        internal DevelopmentInstallationOrderSnapshot[] InstallationOrders;
        internal bool Paused;
        [System.Runtime.Serialization.OptionalField] internal MatchExperienceSharingPolicy ExperienceSharing;
        [System.Runtime.Serialization.OptionalField] internal MatchGrowthPolicy Growth;
        [System.Runtime.Serialization.OptionalField] internal StaminaPolicy Stamina;
        [System.Runtime.Serialization.OptionalField] internal FacilityRetrievalPolicy FacilityRetrieval;
        [System.Runtime.Serialization.OptionalField] internal bool ExpandedRoster;
        [System.Runtime.Serialization.OptionalField] internal ManualAidCheckpoint ManualAid;
        [System.Runtime.Serialization.OptionalField]
        internal string[] DiscoveredRegions;
        [System.Runtime.Serialization.OptionalField] internal string[] CompletedExplorationObjectives;
        [System.Runtime.Serialization.OptionalField] internal DevelopmentResearchApproach ResearchApproach;
        [System.Runtime.Serialization.OptionalField] internal DevelopmentPickupApproach[] PickupApproaches;
    }

    [Serializable]
    internal sealed class DevelopmentArmorShieldCheckpoint
    {
        internal double Current, RecoveryDelay;
    }

    [Serializable]
    internal sealed class DevelopmentMemberSnapshot
    {
        internal int Id;
        internal string Role, Name;
        internal DevelopmentVitalsCheckpoint Vitals;
        internal DevelopmentSupportCheckpoint Support;
        internal DevelopmentDemolitionCheckpoint Demolition;
        internal DevelopmentLogisticsCheckpoint Logistics;
        internal ProgressCheckpoint Progress;
        [System.Runtime.Serialization.OptionalField] internal GrowthPlan GrowthPreset;
        [System.Runtime.Serialization.OptionalField] internal bool[] GrowthSpentAp, GrowthSpentSp;
        internal InventoryCheckpoint Inventory;
        [System.Runtime.Serialization.OptionalField] internal AutomaticRecoveryItems RecoveryOptions;
        [System.Runtime.Serialization.OptionalField] internal AutomaticPickupPreference AutomaticPickup;
        [System.Runtime.Serialization.OptionalField] internal bool AutomaticPickupTravel;
        [System.Runtime.Serialization.OptionalField]
        internal DevelopmentArmorShieldCheckpoint ArmorShield;
        [System.Runtime.Serialization.OptionalField] internal double? ShieldCapacityExercise;
        [System.Runtime.Serialization.OptionalField] internal ItemCheckpoint DevelopmentStartingItem;
        [System.Runtime.Serialization.OptionalField] internal Guid? MovementPracticeFrameId;
        [System.Runtime.Serialization.OptionalField]
        internal DevelopmentLegacySupportCheckpoint LegacySupport;
        [System.Runtime.Serialization.OptionalField] internal DevelopmentSupplyScanCheckpoint SupplyScan;
        [System.Runtime.Serialization.OptionalField] internal DevelopmentUavSupportCheckpoint UavSupport;
        [System.Runtime.Serialization.OptionalField] internal DevelopmentSourceBuffCheckpoint SourceBuff;
        [System.Runtime.Serialization.OptionalField] internal double SignalCooldownRemaining, ManaExerciseCooldownRemaining;
        [System.Runtime.Serialization.OptionalField] internal double TankSummonRemaining, TankRepairRemaining;
        [System.Runtime.Serialization.OptionalField]
        internal DevelopmentRadioCheckpoint Radio;
        [System.Runtime.Serialization.OptionalField]
        internal DevelopmentMedicEffectsCheckpoint MedicEffects;
        [System.Runtime.Serialization.OptionalField] internal TraitCheckpoint DevelopmentTraits;
        [System.Runtime.Serialization.OptionalField] internal RechargeCheckpoint BarricadeRecharge;
        [System.Runtime.Serialization.OptionalField] internal double ScoutMarkerRemaining, ScoutLeapRemaining;
        [System.Runtime.Serialization.OptionalField] internal bool PracticeInactive;
        [System.Runtime.Serialization.OptionalField] internal int? RevivalTarget;
        [System.Runtime.Serialization.OptionalField] internal int RevivalRank;
        [System.Runtime.Serialization.OptionalField] internal double RevivalCooldown, RevivalRemaining;
        internal double FloorMoveRemaining, HealthEnhancementRemaining, MobilityEnhancementRemaining, MedicalRemaining;
        [System.Runtime.Serialization.OptionalField] internal RecoveryTuning MedicalRecoveryTuning;
        internal double GeneralJumpRemaining, ActionLockRemaining;
        internal InjuryCheckpoint[] Injuries;
        [System.Runtime.Serialization.OptionalField] internal ClassifiedHealthLoss[] HealthLossByType;
        internal float Stamina;
        internal bool Sprint, Moving;
        internal Vector3 Position, Destination;
        [System.Runtime.Serialization.OptionalField] internal Vector3[] QueuedMoves;
    }

    internal sealed partial class DevelopmentRoster
    {
        internal ExperienceSharing ExperienceSharing { get; set; }

        internal DevelopmentTrainingCheckpoint CaptureTraining(IReadOnlyList<SquadUnit> units,
            IReadOnlyList<SquadUnit> selected, Func<Vector3, int> floor, bool paused,
            EnvironmentPartCheckpoint[] environmentParts, SquadGroupCheckpoint[] groups)
        {
            return new DevelopmentTrainingCheckpoint
            {
                TeamName = Formation.TeamName, Leader = Formation.Leader.Id, ExpandedRoster = ExpandedRoster,
                Environment = Environment.Capture(), Paused = paused, Expedition = Expedition?.Capture(),
                EnvironmentParts = environmentParts, IncludesPassageStates = true,
                DiscoveredRegions = DiscoveredRegions.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                CompletedExplorationObjectives = ExplorationObjectives?.Capture(),
                Locker = Locker.CaptureInventory(Clock).slots, LockerPoint = LockerPoint,
                Installations = CaptureInstallations(floor), InstallationOrders = CaptureInstallationOrders(units),
                FacilityRetrieval = FacilityRetrieval, ExperienceSharing = ExperienceSharing.Capture(), Growth = matchGrowth.Copy(), Stamina = Stamina,
                FixedSupplies = CaptureCrates(FixedSupplies, floor),
                ScheduledSupplies = CaptureCrates(ScheduledSupplies, floor), SupplySchedule = SupplySchedule.Capture(),
                DroppedGear = CaptureCrates(DroppedGear, floor),
                Inspected = Selected?.Member.Id ?? Formation.Leader.Id,
                Selected = selected.Select(unit => unit.DeploymentMember.Id).ToArray(), Groups = groups,
                Members = units.Select(unit => StateFor(unit.DeploymentMember).CaptureMember(unit.Navigation, Clock)).ToArray(),
                Supplies = CaptureCrates(TrainingSupplies, floor),
                Reveals = Reveals.CaptureReveal(Clock), BurnExercise = BurnExercise.Capture(), BioExercises = BioExercises.Capture()
            };
        }

        private SupplyCheckpoint[] CaptureCrates(IEnumerable<SupplyCrate> crates, Func<Vector3, int> floor) =>
            crates.Where(crate => !crate.IsEmpty).Select(crate => crate.CaptureSupply(Clock, floor(crate.Position))).ToArray();

        internal static DevelopmentRoster RestoreTraining(DevelopmentTrainingCheckpoint saved, FormationSettings formation,
            StaminaPolicy stamina, Func<string, ItemDefinition> resolve, Func<Vector3, bool> validPoint, Map01Layout map, float pickupDistance,
            bool expandedRoster = false)
        {
            if (saved?.Kind != DevelopmentTrainingCheckpoint.Format || saved.ExpandedRoster != expandedRoster ||
                !saved.Stamina.CanRestore || saved.Members == null || saved.Members.Length == 0 ||
                saved.Members.Length > formation.maxSquadSize || saved.Selected == null ||
                saved.Selected.Distinct().Count() != saved.Selected.Length || saved.Supplies == null || saved.Reveals == null)
                return null;

            var exercise = DevelopmentBurnExercise.Restore(saved.BurnExercise);
            var environment = DevelopmentEnvironment.Restore(map, saved.Environment);
            if (exercise == null || environment == null || !saved.ExperienceSharing.CanRestore || !saved.Growth.CanRestore ||
                !saved.FacilityRetrieval.TryRestore(out var retrieval)) return null;
            var policy = saved.Stamina.WithFallback(stamina);
            var roster = new DevelopmentRoster(formation, policy.capacity, expandedRoster, saved.Growth.Restore(), policy)
            {
                BurnExercise = exercise, Environment = environment, FacilityRetrieval = retrieval,
                ExperienceSharing = new ExperienceSharing(saved.ExperienceSharing.Restore())
            };
            roster.InitializeExplorationObjectives(map);
            if (!roster.ExplorationObjectives.TryRestore(saved.CompletedExplorationObjectives, environment.Elapsed)) return null;
            roster.SupplySchedule = DevelopmentSupplySchedule.Restore(saved.SupplySchedule, map, environment, resolve, validPoint, pickupDistance);
            if (roster.SupplySchedule == null) return null;
            var tiers = roster.SupplySchedule.TierPolicy;
            var ids = new HashSet<Guid>();
            foreach (string id in saved.DiscoveredRegions ?? Array.Empty<string>())
                if (!map.TryGetRegion(id, out _) || !roster.DiscoveredRegions.Add(id)) return null;
            if (saved.EnvironmentParts == null) return null;
            foreach (var part in saved.EnvironmentParts)
                if (part?.Valid != true || !UniqueId(part.id, ids)) return null;
            MapSupplyPlacement supplyPlacement = null;
            foreach (var row in saved.Members)
            {
                if (row == null || !validPoint(row.Position) || (row.Moving && !validPoint(row.Destination)) ||
                    (row.Logistics?.Pending is { } supply && !ValidSupplyLanding(supply.Landing)) ||
                    (row.Radio?.Pending is { Slot: GrowthSkill.Training } radio && !ValidSupplyLanding(radio.Point)) ||
                    roster.Formation.TryAdd(row.Role, row.Id) != FormationIssue.None) return null;
                var member = roster.Formation.Members[^1];
                if (string.IsNullOrWhiteSpace(row.Name) || !member.TryRename(row.Name)) return null;
                var state = DevelopmentRosterMember.RestoreMember(row, member, roster.Design(row.Role), policy.capacity,
                    resolve, ids, validPoint, environment.Elapsed, tiers, roster.matchGrowth);
                if (state == null) return null;
                roster.states.Add(row.Id, state);
            }

            bool MatchesSavedFloor(Vector3 point, int floor) =>
                MapFloorRules.TryResolveAreaFloor(map, point, out int actual) && actual == floor;

            bool ValidSupplyLanding(Vector3 point) =>
                (supplyPlacement ??= new MapSupplyPlacement(map)).TryResolveLanding(point, out _);

            var revivalTargets = new HashSet<int>();
            foreach (var state in roster.states.Values)
                if (state.RevivalTarget is int target && (!revivalTargets.Add(target) ||
                    !roster.states.TryGetValue(target, out var inactive) || !inactive.PracticeInactive)) return null;
            if (saved.Selected.Any(id => !roster.states.TryGetValue(id, out var selected) || selected.PracticeInactive) ||
                !roster.states.TryGetValue(saved.Inspected, out var inspected) ||
                !roster.states.TryGetValue(saved.Leader, out var leader)) return null;
            if (saved.Groups != null)
            {
                var validGroupIds = new HashSet<string>(roster.states.Keys.Select(DevelopmentMemberKey), StringComparer.Ordinal);
                var slots = new HashSet<int>();
                foreach (var group in saved.Groups)
                    if (group == null || group.slot is < 0 or >= ShortcutBindings.GroupCount || !slots.Add(group.slot) ||
                        group.members is not { Length: > 0 } ||
                        group.members.Distinct(StringComparer.Ordinal).Count() != group.members.Length ||
                        !group.members.All(validGroupIds.Contains)) return null;
            }
            roster.Formation.TeamName = saved.TeamName;
            roster.Formation.SetLeader(leader.Member);
            roster.Selected = inspected;

            if (!RestoreCrates(saved.ScheduledSupplies, roster.ScheduledSupplies, SupplySource.ScheduledFarmQa) ||
                !RestoreCrates(saved.DroppedGear, roster.DroppedGear, SupplySource.Dropped) ||
                !RestoreCrates(saved.Supplies, roster.TrainingSupplies, SupplySource.RadioSupport) ||
                !RestoreCrates(saved.FixedSupplies, roster.FixedSupplies, SupplySource.Fixed) ||
                (saved.LockerPoint.HasValue && !validPoint(saved.LockerPoint.Value))) return null;
            roster.FixedSuppliesPopulated = true;
            // A checkpoint has already departed. Keep saved vitals and supplies, including older saves.
            roster.initialDeploymentPrepared = true;
            roster.LockerPoint = saved.LockerPoint;
            roster.Locker = UnitInventory.RestoreStorage(saved.Locker, id =>
            {
                var definition = resolve(id);
                return UnitCommand.DevelopmentStorageItem(definition) ? definition : null;
            }, ids, 0);
            if (roster.Locker == null || (!roster.LockerPoint.HasValue && !roster.Locker.StorageEmpty)) return null;

            bool RestoreCrates(SupplyCheckpoint[] snapshots, List<SupplyCrate> crates, SupplySource source)
            {
                if (snapshots == null) return false;
                var survivingScheduled = source == SupplySource.ScheduledFarmQa
                    ? new Dictionary<string, int>(StringComparer.Ordinal) : null;
                foreach (var crate in snapshots)
                {
                    if (crate?.Valid != true ||
                        (crate.source != source && !(source == SupplySource.RadioSupport && crate.source == SupplySource.InitialSuppliesQa)) ||
                        (source == SupplySource.Fixed && crate.storage != SupplyStorage.Loose) ||
                        !MatchesSavedFloor(crate.position, crate.floor) || !UniqueId(crate.id, ids)) return false;
                    var items = crate.items.Select(item => ItemInstance.FromCheckpoint(item, resolve, ids, 0, 0)).ToArray();
                    if (items.Any(item => item == null || !item.Definition.SameDefinition(items[0].Definition)) ||
                        (source == SupplySource.Fixed && !UnitCommand.DevelopmentFixedItem(items[0].Definition))) return false;
                    if (crate.source == SupplySource.InitialSuppliesQa && !InitialSupplyReward.ValidCrate(crate, items)) return false;
                    if (crate.source == SupplySource.RadioSupport)
                    {
                        var definition = items[0].Definition;
                        bool gearDelivery = DevelopmentSupplySchedule.AllowsGearRequest(definition.Id, environment.Elapsed, tiers);
                        bool legacyGear = DevelopmentSupplySchedule.IsLegacyGearRequestItem(definition.Id, environment.Elapsed, tiers);
                        var expected = gearDelivery && definition.Kind == ItemKind.Armor ? SupplyStorage.Equipment : SupplyStorage.Loose;
                        if (crate.storage != expected || ((gearDelivery || legacyGear) && items.Length != 1) ||
                            ((definition.Kind is ItemKind.Armor or ItemKind.Part || DevelopmentSupplySchedule.IsCatalogSupplyRecord(definition)) && !gearDelivery)) return false;
                    }
                    if (survivingScheduled != null)
                    {
                        var definition = items[0].Definition;
                        survivingScheduled.TryGetValue(definition.Id, out int alreadyCounted);
                        if (!roster.SupplySchedule.ValidGroundBundle(crate, definition, alreadyCounted)) return false;
                        if (definition.Kind != ItemKind.Armor)
                            survivingScheduled[definition.Id] = alreadyCounted + items.Length;
                    }
                    if (source == SupplySource.Dropped)
                    {
                        var definition = items[0].Definition;
                        bool armor = crate.storage == SupplyStorage.Equipment && UnitCommand.IsDevelopmentArmor(definition);
                        bool lockerContents = crate.storage == SupplyStorage.Loose && UnitCommand.DevelopmentStorageItem(definition) &&
                            (items.Length <= Math.Max(definition.CheckpointStackLimit, definition.StackLimit +
                                SupplyTrainingRules.StackBonus(definition, GrowthInvestment.Limit)) ||
                            roster.states.Values.Any(state => items.Length <= state.Inventory.GeneralStackLimit(definition)));
                        if (!armor && !lockerContents) return false;
                    }
                    crates.Add(SupplyCrate.RestorePreview(crate, items));
                }
                return true;
            }

            var scoutMarkerCounts = new Dictionary<int, int>();
            foreach (var reveal in saved.Reveals)
            {
                if (reveal?.Valid != true || !reveal.planar || !validPoint(reveal.point) ||
                    !UniqueId(reveal.id, ids)) return null;
                if (reveal.source == RevealSource.General)
                {
                    if (UnitCommand.IsDevelopmentScoutMarker(reveal.owner))
                    {
                        if (!UnitCommand.TryReadDevelopmentScoutMarkerOwner(reveal.owner, out int owner) ||
                            !roster.states.TryGetValue(owner, out var scout) || scout.Member.RoleId != ClassSkills.Scout ||
                            !MatchesScoutMarker(scout, reveal)) return null;
                        scoutMarkerCounts.TryGetValue(owner, out int markers);
                        if (markers >= Encounter.ReconRadarLimit) return null;
                        scoutMarkerCounts[owner] = markers + 1;
                    }
                    else if (reveal.remaining > 5 || reveal.radius != 100) return null;
                }
                else if (!MatchesInventoryLight("flare") && !MatchesInventoryLight("flare-tool")) return null;

                bool MatchesInventoryLight(string id) => resolve(id) is ItemDefinition item &&
                    reveal.radius == item.Magnitude && reveal.remaining <= item.Duration;
            }
            roster.Reveals.RestoreFrom(FlareVision.RestorePreview(saved.Reveals, 0));
            roster.BioExercises = DevelopmentBioExercises.Restore(saved.BioExercises, ids, validPoint, expandedRoster);
            if (roster.BioExercises == null || !roster.PrepareInstallationRestore(saved, resolve, validPoint, map, ids)) return null;
            if (saved.Expedition != null)
            {
                roster.Expedition = DevelopmentExpedition.Restore(saved.Expedition, map, roster, saved.Members);
                if (roster.Expedition == null || saved.Selected.Any(roster.Expedition.HasBoarded)) return null;
            }
            return roster.Start() == FormationIssue.None ? roster : null;
        }

        private static bool MatchesScoutMarker(DevelopmentRosterMember owner, RevealCheckpoint reveal)
        {
            for (int rank = 1; rank <= owner.Progression.SkillRank(GrowthSkill.W); rank++)
                if (ClassSkills.ReconRadar.TryGetRank(rank, out var data) && reveal.radius == data.AreaRadius &&
                    reveal.remaining <= data.Duration) return true;
            return false;
        }

        internal static string DevelopmentMemberKey(int id) => id.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static bool UniqueId(string id, HashSet<Guid> ids) =>
            Guid.TryParseExact(id, "N", out var key) && key != Guid.Empty && ids.Add(key);
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal DevelopmentMemberSnapshot CaptureMember(UnitNavigation movement, double? trainingNow = null)
        {
            bool settledWalk = movement.AutomaticPickupTravel && movement.PathFinished(out bool reached) &&
                reached && movement.Agent.velocity.sqrMagnitude == 0;
            bool moving = movement.HasDestination && !settledWalk;
            return new DevelopmentMemberSnapshot
            {
                Id = Member.Id, Role = Member.RoleId, Name = Member.Name,
                Vitals = vitals?.Capture(), Support = support?.Capture(), Demolition = demolition?.Capture(),
                Logistics = logistics?.Capture(clock),
                Progress = Design == null || Design.Qa21SourceOnly ? Progression.CaptureProgress() : null,
                GrowthPreset = Growth.Plan.Copy(), GrowthSpentAp = Growth.CaptureSpent(false), GrowthSpentSp = Growth.CaptureSpent(true),
                Inventory = Inventory.CaptureInventory(clock), RecoveryOptions = RecoveryOptions,
                AutomaticPickup = AutomaticPickup, AutomaticPickupTravel = moving && movement.AutomaticPickupTravel,
                ArmorShield = CaptureArmorShield(),
                DevelopmentStartingItem = Inventory.DevelopmentStartingItem?.CaptureItem(clock),
                MovementPracticeFrameId = MovementPracticeFrame?.InstanceId,
                LegacySupport = CaptureLegacySupport(), UavSupport = CaptureUavSupport(trainingNow ?? clock),
                SourceBuff = CaptureSourceBuff(),
                SupplyScan = CaptureSupplyScan(), SignalCooldownRemaining = SignalCooldown,
                ManaExerciseCooldownRemaining = ManaExerciseCooldown,
                TankSummonRemaining = TankSummonCooldown, TankRepairRemaining = TankRepairCooldown,
                Radio = CaptureRadio(),
                MedicEffects = CaptureMedicEffects(),
                DevelopmentTraits = CaptureDevelopmentTraits(),
                BarricadeRecharge = CaptureBarricadeRecharge(),
                ScoutMarkerRemaining = ScoutSupportCooldown(GrowthSkill.W), ScoutLeapRemaining = ScoutSupportCooldown(GrowthSkill.R),
                PracticeInactive = PracticeInactive, RevivalTarget = RevivalTarget,
                RevivalCooldown = RevivalCooldown, RevivalRemaining = RevivalRemaining, RevivalRank = revivalRank,
                FloorMoveRemaining = CheckpointNumber.Remaining(floorMoveReadyAt, clock),
                HealthEnhancementRemaining = HealthEnhancementRemaining, MobilityEnhancementRemaining = MobilityEnhancementRemaining,
                MedicalRemaining = MedicalRemaining,
                MedicalRecoveryTuning = MedicalRemaining > 0 ? medicalRecoveryTuning : default,
                GeneralJumpRemaining = movement.GeneralJumpRemaining(clock), ActionLockRemaining = DevelopmentActionLockRemaining,
                Injuries = developmentInjuries.CaptureInjuries(clock), HealthLossByType = classifiedHealthLoss?.ToArray(),
                Position = movement.transform.position, Destination = moving ? movement.Destination : default, QueuedMoves = QueuedMoves.ToArray(),
                Moving = moving, Sprint = movement.SprintRequested, Stamina = Stamina
            };
        }

        internal static DevelopmentRosterMember RestoreMember(DevelopmentMemberSnapshot row, SquadFormation.Member member,
            DevelopmentRole design, float stamina, Func<string, ItemDefinition> resolve, HashSet<Guid> ids,
            Func<Vector3, bool> validPoint, double trainingElapsed, FarmTierPolicy? tiers = null, MatchGrowthPolicy? growth = null)
        {
            if ((row.QueuedMoves != null && !row.QueuedMoves.All(validPoint)) ||
                !row.AutomaticPickup.Valid || (row.AutomaticPickupTravel && !row.Moving) ||
                !ClassifiedHealthLoss.Valid(row.HealthLossByType) || !CheckpointNumber.Time(row.GeneralJumpRemaining) ||
                row.GeneralJumpRemaining > UnitNavigation.GeneralJumpCooldownSeconds) return null;
            if (!float.IsFinite(row.Stamina) || row.Stamina < 0 || !CheckpointNumber.Time(row.FloorMoveRemaining) ||
                row.FloorMoveRemaining > 45 || (row.FloorMoveRemaining > 0 && row.Role != "infiltration-specialist"))
                return null;
            if (!CheckpointNumber.Time(row.HealthEnhancementRemaining) || row.HealthEnhancementRemaining > HealthEnhancer.Duration ||
                !CheckpointNumber.Time(row.MobilityEnhancementRemaining) || row.MobilityEnhancementRemaining > MobilityEnhancer.Duration ||
                !CheckpointNumber.Time(row.MedicalRemaining) ||
                (row.MedicalRecoveryTuning.Present ? !row.MedicalRecoveryTuning.ValidFor(row.MedicalRemaining) :
                    row.MedicalRemaining > MedicalKit.Duration) ||
                (design == null && (row.MedicalRemaining > 0 ||
                    (row.HealthEnhancementRemaining > 0 && row.LegacySupport == null)))) return null;
            int healthBonus = row.HealthEnhancementRemaining > 0 ? (int)HealthEnhancer.Magnitude : 0;
            var state = new DevelopmentRosterMember(member, design, stamina, growth)
            {
                healthUntil = row.HealthEnhancementRemaining, mobilityUntil = row.MobilityEnhancementRemaining,
                medicalWindow = SupportEffectWindow.Restore(0, row.MedicalRemaining),
                medicalRecoveryTuning = row.MedicalRecoveryTuning.Present ? row.MedicalRecoveryTuning :
                    new RecoveryTuning(MedicalKit.Duration, MedicalKit.Magnitude),
                classifiedHealthLoss = row.HealthLossByType?.ToList()
            };
            if (!state.RestoreDevelopmentTraits(row.DevelopmentTraits)) return null;
            healthBonus += state.TraitHealthCapacity;

            // Exactly one role's state is allowed in each member snapshot.
            if ((row.Vitals != null) != (state.vitals != null) || (row.Support != null) != (state.support != null) ||
                (row.Logistics != null) != (state.logistics != null) || (row.Demolition != null) != (state.demolition != null) ||
                (row.Progress != null) != (design == null || design.Qa21SourceOnly) || (row.Vitals != null && row.Vitals.role != row.Role) ||
                (row.Support != null && row.Support.role != row.Role)) return null;

            var logisticsProgress = row.Logistics != null ? UnitProgression.FromCheckpoint(row.Logistics.Progress, growth) : null;
            if (row.Logistics != null && logisticsProgress == null) return null;
            var inventory = UnitInventory.FromCheckpoint(row.Inventory, row.Role, false, false, resolve, ids, 0, logisticsProgress,
                state.TraitStackBonus);
            if (inventory == null || row.Inventory.detachingPart >= 0 || !row.RecoveryOptions.Valid ||
                (row.Inventory.automaticRecoveryPending & ~row.RecoveryOptions.enabled) != RecoveryItem.None)
                return null;
            state.RecoveryOptions = row.RecoveryOptions;
            state.AutomaticPickup = row.AutomaticPickup;
            if (inventory.IsUsing && (inventory.PendingUseSlot >= inventory.Capacity ||
                !UnitInventory.IsDevelopmentConsumable(inventory.At(inventory.PendingUseSlot)?.Definition) ||
                row.Inventory.useRemaining > inventory.At(inventory.PendingUseSlot).Definition.UseTime)) return null;
            var gear = state.DevelopmentEnergyGearFor(inventory);
            if (row.Vitals != null && (state.vitals = DevelopmentVitals.Restore(row.Vitals, 0, healthBonus, gear, growth)) == null) return null;
            if (row.Support != null && (state.support = DevelopmentSupportState.Restore(row.Support, 0, healthBonus, gear, growth)) == null) return null;
            if (row.Demolition != null && (state.demolition = DevelopmentDemolition.Restore(row.Demolition, 0, healthBonus, gear, growth)) == null) return null;
            if (row.Logistics != null && (state.logistics = DevelopmentLogistics.Restore(row.Logistics,
                logisticsProgress, inventory, validPoint, healthBonus, gear, trainingElapsed, tiers)) == null) return null;
            state.Progression = state.vitals?.Progression ?? state.support?.Progression ?? state.demolition?.Progression ??
                logisticsProgress ?? UnitProgression.FromCheckpoint(row.Progress, growth);
            if (state.Progression == null || (design?.Qa21SourceOnly == true &&
                (state.Progression.SkillRank(GrowthSkill.Training) > design.Qa21TrainingRankLimit ||
                    (!design.SupportsQa21Slot(GrowthSkill.Q) && state.Progression.SkillRank(GrowthSkill.Q) > 0) ||
                    (!design.SupportsQa21Slot(GrowthSkill.W) && state.Progression.SkillRank(GrowthSkill.W) > 0) ||
                    (!design.SupportsQa21Slot(GrowthSkill.E) && state.Progression.SkillRank(GrowthSkill.E) > 0) ||
                    state.Progression.SkillRank(GrowthSkill.R) > 0))) return null;
            state.startingArmorPending = false;
            state.SetTrainingInventory(inventory);
            if (!state.RestoreDevelopmentStartingItem(row.DevelopmentStartingItem, ids) ||
                !state.RestoreMovementPracticeFrame(row.MovementPracticeFrameId) ||
                row.Stamina > state.StaminaCapacity || !state.RestoreArmorShield(row.ArmorShield) ||
                !state.RestoreLegacySupport(row.LegacySupport) || !state.RestoreDevelopmentStatuses(row) ||
                !state.RestoreRevival(row) || !state.MigrateShieldCapacityExercise(row.ShieldCapacityExercise) ||
                !state.RestoreRadio(row.Radio, validPoint) ||
                !state.RestoreMedicEffects(row.MedicEffects) || !state.RestoreBarricadeRecharge(row.BarricadeRecharge) ||
                !state.RestoreScoutSupport(row) || !state.RestoreSupplyScan(row.SupplyScan, validPoint) ||
                !state.RestoreSignalCooldown(row.SignalCooldownRemaining) ||
                !state.RestoreManaExerciseCooldown(row.ManaExerciseCooldownRemaining) ||
                !state.RestoreTankSupportCooldowns(row.TankSummonRemaining, row.TankRepairRemaining) ||
                !state.RestoreUavSupport(row.UavSupport, ids, validPoint) || !state.RestoreSourceBuff(row.SourceBuff)) return null;
            if (state.Health <= 0) state.developmentTraits?.ClearLastStandBuff();
            if (!state.TryRestoreGrowth(row)) return null;
            if (row.QueuedMoves != null)
                foreach (var point in row.QueuedMoves) state.QueuedMoves.Enqueue(point);
            state.floorMoveReadyAt = row.FloorMoveRemaining;
            return state;
        }

        private bool TryRestoreGrowth(DevelopmentMemberSnapshot row)
        {
            if (row.GrowthPreset == null)
                return row.GrowthSpentAp == null && row.GrowthSpentSp == null;
            if (!row.GrowthPreset.IsValid ||
                !ValidTrack(row.GrowthSpentAp, false) || !ValidTrack(row.GrowthSpentSp, true)) return false;
            autoGrowth = CreateGrowth(row.GrowthPreset, row.GrowthSpentAp, row.GrowthSpentSp);
            return true;

            bool ValidTrack(bool[] spent, bool skill)
            {
                if (spent?.Length != GrowthPlan.Levels) return false;
                // Earlier steps can be manually covered after the player edits a preset.
                for (int step = 0; step < spent.Length; step++)
                    if (spent[step] && (step >= Progression.Level || row.GrowthPreset.Choice(skill, step) == GrowthPlan.Skip))
                        return false;
                return true;
            }
        }
    }
}
