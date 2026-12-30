using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentTrainingCheckpoint
    {
        internal const string Format = "qa16-training:8";
        internal string Kind = Format, TeamName;
        internal int Leader, Inspected;
        internal DevelopmentMemberSnapshot[] Members;
        internal int[] Selected;
        internal SupplyCheckpoint[] Supplies, FixedSupplies, ScheduledSupplies;
        internal DevelopmentSupplyScheduleCheckpoint SupplySchedule;
        internal InventorySlotCheckpoint[] Locker;
        internal Vector3? LockerPoint;
        internal RevealCheckpoint[] Reveals;
        internal DevelopmentBurnExerciseCheckpoint BurnExercise;
        internal DevelopmentBioExerciseCheckpoint BioExercises;
        internal DevelopmentEnvironmentCheckpoint Environment;
        internal bool Paused;
    }

    internal sealed class DevelopmentMemberSnapshot
    {
        internal int Id;
        internal string Role, Name;
        internal DevelopmentVitalsCheckpoint Vitals;
        internal DevelopmentSupportCheckpoint Support;
        internal DevelopmentDemolitionCheckpoint Demolition;
        internal DevelopmentLogisticsCheckpoint Logistics;
        internal ProgressCheckpoint Progress;
        internal InventoryCheckpoint Inventory;
        internal double FloorMoveRemaining, HealthEnhancementRemaining, MobilityEnhancementRemaining;
        internal float Stamina;
        internal bool Sprint, Moving;
        internal Vector3 Position, Destination;
    }

    internal sealed partial class DevelopmentRoster
    {
        internal DevelopmentTrainingCheckpoint CaptureTraining(IReadOnlyList<SquadUnit> units,
            IReadOnlyList<SquadUnit> selected, Func<Vector3, int> floor, bool paused)
        {
            return new DevelopmentTrainingCheckpoint
            {
                TeamName = Formation.TeamName, Leader = Formation.Leader.Id,
                Environment = Environment.Capture(), Paused = paused,
                Locker = Locker.CaptureInventory(Clock).slots, LockerPoint = LockerPoint,
                FixedSupplies = CaptureCrates(FixedSupplies, floor),
                ScheduledSupplies = CaptureCrates(ScheduledSupplies, floor), SupplySchedule = SupplySchedule.Capture(),
                Inspected = Selected?.Member.Id ?? Formation.Leader.Id,
                Selected = selected.Select(unit => unit.DeploymentMember.Id).ToArray(),
                Members = units.Select(unit => StateFor(unit.DeploymentMember).CaptureMember(unit.Navigation)).ToArray(),
                Supplies = CaptureCrates(TrainingSupplies, floor),
                Reveals = Reveals.CaptureReveal(Clock), BurnExercise = BurnExercise.Capture(), BioExercises = BioExercises.Capture()
            };
        }

        private SupplyCheckpoint[] CaptureCrates(IEnumerable<SupplyCrate> crates, Func<Vector3, int> floor) =>
            crates.Where(crate => !crate.IsEmpty).Select(crate => crate.CaptureSupply(Clock, floor(crate.Position))).ToArray();

        internal static DevelopmentRoster RestoreTraining(DevelopmentTrainingCheckpoint saved, FormationSettings formation,
            float stamina, Func<string, ItemDefinition> resolve, Func<Vector3, bool> validPoint, Map01Layout map, float pickupDistance)
        {
            if (saved?.Kind != DevelopmentTrainingCheckpoint.Format || saved.Members == null || saved.Members.Length == 0 ||
                saved.Members.Length > formation.maxSquadSize || saved.Selected == null ||
                saved.Selected.Distinct().Count() != saved.Selected.Length || saved.Supplies == null || saved.Reveals == null)
                return null;

            var exercise = DevelopmentBurnExercise.Restore(saved.BurnExercise);
            var environment = DevelopmentEnvironment.Restore(map, saved.Environment);
            if (exercise == null || environment == null) return null;
            var roster = new DevelopmentRoster(formation, stamina) { BurnExercise = exercise, Environment = environment };
            var ids = new HashSet<Guid>();
            foreach (var row in saved.Members)
            {
                if (row == null || !validPoint(row.Position) || (row.Moving && !validPoint(row.Destination)) ||
                    roster.Formation.TryAdd(row.Role, row.Id) != FormationIssue.None) return null;
                var member = roster.Formation.Members[^1];
                if (string.IsNullOrWhiteSpace(row.Name) || !member.TryRename(row.Name)) return null;
                var state = DevelopmentRosterMember.RestoreMember(row, member, roster.Design(row.Role), stamina,
                    resolve, ids, validPoint);
                if (state == null) return null;
                roster.states.Add(row.Id, state);
            }

            if (saved.Selected.Any(id => !roster.states.ContainsKey(id)) ||
                !roster.states.TryGetValue(saved.Inspected, out var inspected) ||
                !roster.states.TryGetValue(saved.Leader, out var leader)) return null;
            roster.Formation.TeamName = saved.TeamName;
            roster.Formation.SetLeader(leader.Member);
            roster.Selected = inspected;

            roster.SupplySchedule = DevelopmentSupplySchedule.Restore(saved.SupplySchedule, map, environment,
                resolve, validPoint, pickupDistance);
            if (roster.SupplySchedule == null ||
                !RestoreCrates(saved.ScheduledSupplies, roster.ScheduledSupplies, SupplySource.ScheduledFarmQa) ||
                !RestoreCrates(saved.Supplies, roster.TrainingSupplies, SupplySource.RadioSupport) ||
                !RestoreCrates(saved.FixedSupplies, roster.FixedSupplies, SupplySource.Fixed) ||
                (saved.LockerPoint.HasValue && !validPoint(saved.LockerPoint.Value))) return null;
            roster.FixedSuppliesPopulated = true;
            roster.LockerPoint = saved.LockerPoint;
            roster.Locker = UnitInventory.RestoreStorage(saved.Locker, id =>
            {
                var definition = resolve(id);
                return UnitCommand.DevelopmentFixedItem(definition) ? definition : null;
            }, ids, 0);
            if (roster.Locker == null || (!roster.LockerPoint.HasValue && !roster.Locker.StorageEmpty)) return null;

            bool RestoreCrates(SupplyCheckpoint[] snapshots, List<SupplyCrate> crates, SupplySource source)
            {
                if (snapshots == null) return false;
                foreach (var crate in snapshots)
                {
                    if (crate?.Valid != true || crate.source != source ||
                        (source != SupplySource.ScheduledFarmQa && crate.storage != SupplyStorage.Loose) ||
                        !validPoint(crate.position) || !UniqueId(crate.id, ids)) return false;
                    var items = crate.items.Select(item => ItemInstance.FromCheckpoint(item, resolve, ids, 0, 0)).ToArray();
                    if (items.Any(item => item == null || !item.Definition.SameDefinition(items[0].Definition)) ||
                        (source == SupplySource.Fixed && !UnitCommand.DevelopmentFixedItem(items[0].Definition))) return false;
                    if (source == SupplySource.ScheduledFarmQa &&
                        (!DevelopmentSupplySchedule.Allows(items[0].Definition) || !roster.SupplySchedule.IsStation(crate.position) ||
                         crate.storage != (items[0].Definition.Kind == ItemKind.Armor ? SupplyStorage.Equipment : SupplyStorage.Loose)))
                        return false;
                    crates.Add(SupplyCrate.RestorePreview(crate, items));
                }
                return true;
            }

            foreach (var reveal in saved.Reveals)
            {
                if (reveal?.Valid != true || reveal.source != RevealSource.General || !reveal.planar ||
                    reveal.remaining > 5 || reveal.radius != 100 || !validPoint(reveal.point) ||
                    !UniqueId(reveal.id, ids)) return null;
            }
            roster.Reveals.RestoreFrom(FlareVision.RestorePreview(saved.Reveals, 0));
            roster.BioExercises = DevelopmentBioExercises.Restore(saved.BioExercises, ids, validPoint);
            if (roster.BioExercises == null) return null;
            return roster.Start() == FormationIssue.None ? roster : null;
        }

        private static bool UniqueId(string id, HashSet<Guid> ids) =>
            Guid.TryParseExact(id, "N", out var key) && key != Guid.Empty && ids.Add(key);
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal DevelopmentMemberSnapshot CaptureMember(UnitNavigation movement) => new()
        {
            Id = Member.Id, Role = Member.RoleId, Name = Member.Name,
            Vitals = vitals?.Capture(), Support = support?.Capture(), Demolition = demolition?.Capture(),
            Logistics = logistics?.Capture(clock),
            Progress = Design == null ? Progression.CaptureProgress() : null,
            Inventory = Inventory.CaptureInventory(clock),
            FloorMoveRemaining = CheckpointNumber.Remaining(floorMoveReadyAt, clock),
            HealthEnhancementRemaining = HealthEnhancementRemaining, MobilityEnhancementRemaining = MobilityEnhancementRemaining,
            Position = movement.transform.position, Destination = movement.Destination,
            Moving = movement.HasDestination, Sprint = movement.SprintRequested, Stamina = Stamina
        };

        internal static DevelopmentRosterMember RestoreMember(DevelopmentMemberSnapshot row, SquadFormation.Member member,
            DevelopmentRole design, float stamina, Func<string, ItemDefinition> resolve, HashSet<Guid> ids,
            Func<Vector3, bool> validPoint)
        {
            if (!float.IsFinite(row.Stamina) || row.Stamina < 0 || !CheckpointNumber.Time(row.FloorMoveRemaining) ||
                row.FloorMoveRemaining > 45 || (row.FloorMoveRemaining > 0 && row.Role != "infiltration-specialist"))
                return null;
            if (!CheckpointNumber.Time(row.HealthEnhancementRemaining) || row.HealthEnhancementRemaining > HealthEnhancer.Duration ||
                !CheckpointNumber.Time(row.MobilityEnhancementRemaining) || row.MobilityEnhancementRemaining > MobilityEnhancer.Duration ||
                (design == null && row.HealthEnhancementRemaining > 0)) return null;
            int healthBonus = row.HealthEnhancementRemaining > 0 ? (int)HealthEnhancer.Magnitude : 0;
            var state = new DevelopmentRosterMember(member, design, stamina)
            {
                healthUntil = row.HealthEnhancementRemaining, mobilityUntil = row.MobilityEnhancementRemaining
            };
            // Exactly one role's state is allowed in each member snapshot.
            if ((row.Vitals != null) != (state.vitals != null) || (row.Support != null) != (state.support != null) ||
                (row.Logistics != null) != (state.logistics != null) || (row.Demolition != null) != (state.demolition != null) ||
                (row.Progress != null) != (design == null) || (row.Vitals != null && row.Vitals.role != row.Role) ||
                (row.Support != null && row.Support.role != row.Role)) return null;

            if (row.Vitals != null) state.vitals = DevelopmentVitals.Restore(row.Vitals, 0, healthBonus);
            if (row.Support != null) state.support = DevelopmentSupportState.Restore(row.Support, 0, healthBonus);
            if (row.Demolition != null) state.demolition = DevelopmentDemolition.Restore(row.Demolition, 0, healthBonus);
            var progress = state.vitals?.Progression ?? state.support?.Progression ?? state.demolition?.Progression ??
                UnitProgression.FromCheckpoint(row.Logistics?.Progress ?? row.Progress);
            if (progress == null) return null;
            state.Inventory = UnitInventory.FromCheckpoint(row.Inventory, row.Role, false, false, resolve, ids, 0,
                row.Logistics == null ? null : progress);
            if (state.Inventory == null || row.Inventory.detachingPart >= 0 ||
                row.Inventory.automaticRecoveryPending != RecoveryItem.None || row.Inventory.suppressedRecovery != RecoveryItem.None)
                return null;
            if (state.Inventory.IsUsing && (state.Inventory.PendingUseSlot >= state.Inventory.Capacity ||
                !UnitInventory.IsDevelopmentConsumable(state.Inventory.At(state.Inventory.PendingUseSlot)?.Definition) ||
                row.Inventory.useRemaining > state.Inventory.At(state.Inventory.PendingUseSlot).Definition.UseTime)) return null;
            if (row.Logistics != null)
            {
                state.logistics = DevelopmentLogistics.Restore(row.Logistics, progress, state.Inventory, validPoint, healthBonus);
                if (state.logistics == null) return null;
            }
            state.Progression = progress;
            if (row.Stamina > state.StaminaCapacity) return null;
            state.floorMoveReadyAt = row.FloorMoveRemaining;
            return state;
        }
    }
}
