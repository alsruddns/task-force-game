using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class UnitSkillOrders
    {
        private readonly SquadUnit unit;
        private readonly Combatant actor;
        private readonly Queue<Request> pending = new();
        private readonly Dictionary<SkillDefinition, SkillRecharge> recharges = new();
        private Request current;
        private double prepareUntil;
        private SkillRankData preparedRank;
        private int preparedRankIndex;
        private bool walking, preparing;
        private Vector3 approachAnchor;
        private float approachRemaining;
        private double approachProgressAt;
        internal const double ApproachStallSeconds = 2;
        private SkillTiming timing;
        private SupportActionPresentation? supportPresentation;
        private bool pumping;
        private int lastManualFrame = -1;
        internal void MarkManualOrder() => lastManualFrame = Time.frameCount;
        internal bool HandledManualOrderThisFrame => lastManualFrame == Time.frameCount;

        private sealed class Request
        {
            internal SkillDefinition Skill;
            internal bool AlongsideOrdinaryTravel;
            internal SkillTarget Target;
            internal string SupportActionId;
            internal Func<Vector3, float, bool> Move;
            internal Func<Combatant, bool> Recover;
            internal Func<SkillResult> PointContact;
            internal float ContactRadius;
            internal string ObjectiveId;
            internal Action<SkillResult> ReportObjective;
            internal SupplyCrate Supply;
            internal int SupplyRevision;
            internal bool ClearsGroundSupply;
            internal Func<SupplyActionResult> TakeSupply;
            internal Action<SupplyActionResult> ReportSupply;
        }

        internal UnitSkillOrders(SquadUnit unit, Combatant actor) { this.unit = unit; this.actor = actor; }
        internal SkillResult Result { get; private set; }
        internal SkillResult LastFailure { get; private set; }
        internal bool TrySupplyPreview(double now, out Vector3 point, out double remaining, SkillDefinition skill = null)
        {
            point = default;
            remaining = 0;
            if (!preparing || !ClassSkills.IsSupplyDelivery(current?.Skill?.Id) ||
                (skill != null && current.Skill != skill)) return false;
            point = current.Target.Point;
            remaining = Math.Max(0, prepareUntil - now);
            return true;
        }

        internal SupportActionPresentation? ReadSupportPresentation(double now) =>
            supportPresentation is { } state && state.Phase == SupportActionPhase.Preparing
                ? state.At(state.Phase, Math.Clamp(prepareUntil - now, 0, state.PreparationSeconds))
                : supportPresentation;

        internal static bool HasSupportPresentation(string skillId) =>
            skillId is ClassSkills.FirstAidId or ClassSkills.ResurrectionId or ClassSkills.MedicStimulantId;

        private void ShowSupportPhase(Request request, SupportActionPhase phase, double duration = 0, bool restoring = false)
        {
            if (!HasSupportPresentation(request.Skill.Id)) return;
            request.SupportActionId ??= Guid.NewGuid().ToString("N");
            if (supportPresentation is { } previous && previous.ActionId == request.SupportActionId && previous.Phase == phase)
                return;

            supportPresentation = new SupportActionPresentation(request.SupportActionId, request.Skill.Id, unit.UnitId,
                request.Target.Ally?.InstallationOwner?.UnitId ?? unit.UnitId, phase, duration, duration);
            if (!restoring) unit.ReportSupportAction(supportPresentation.Value);
        }

        private void FinishSupportPresentation(SupportActionPhase phase, double now)
        {
            var state = ReadSupportPresentation(now);
            supportPresentation = null;
            if (state is { } active)
                unit.ReportSupportAction(active.At(phase, phase == SupportActionPhase.Completed ? 0 : active.RemainingSeconds));
        }

        internal bool IsApproachingRescue => walking && current?.PointContact != null && current.ObjectiveId == null;
        internal string CurrentObjectiveId => current?.ObjectiveId;
        internal SkillDefinition CurrentSkill => current?.Skill;
        internal bool HasNonMovementInteraction => current != null && !IsPlainMove(current);
        internal SupplyCrate GroundSupplyBeingCleared => current?.ClearsGroundSupply == true ? current.Supply : null;
        internal int Pending => pending.Count + (current != null ? 1 : 0);

        internal bool ReservesSupply(SupplyCrate crate) =>
            current?.Supply == crate && current.SupplyRevision == crate.Revision || HasQueuedSupply(crate);

        private bool HasQueuedSupply(SupplyCrate crate)
        {
            foreach (var request in pending)
                if (request.Supply == crate && request.SupplyRevision == crate.Revision) return true;
            return false;
        }

        internal void DiscardDestroyedSupplyOrders(SupplyCrate crate)
        {
            // Rotate only the existing entries so surviving orders keep their place.
            for (int remaining = pending.Count; remaining > 0; remaining--)
            {
                var request = pending.Dequeue();
                if (request.Supply != crate) pending.Enqueue(request);
            }

            if (current?.Supply != crate) return;
            var report = current.ReportSupply;
            if (walking) actor.ApplyOrder(Order.Stop, null, preserveAutomaticRecovery: true);
            InterruptCurrent();
            Fail(SkillResult.NoLoot);
            report?.Invoke(SupplyActionResult.EmptyCrate);
        }

        internal bool HasOnlyQueuedMoves()
        {
            if (Pending == 0 || (current != null && !IsPlainMove(current))) return false;
            foreach (var request in pending)
                if (!IsPlainMove(request)) return false;
            return true;
        }

        private static bool IsPlainMove(Request request) =>
            request.Move != null && request.Skill == null && request.Supply == null &&
            request.Recover == null && request.PointContact == null;

        internal bool CancelActiveInteraction()
        {
            if (current == null || IsPlainMove(current)) return false;
            current.ReportSupply?.Invoke(current.ClearsGroundSupply
                ? SupplyActionResult.GroundSupplyClearCancelled : SupplyActionResult.PickupCancelled);
            current.ReportObjective?.Invoke(SkillResult.Cancelled);
            InterruptCurrent();
            MarkManualOrder();
            Result = SkillResult.Cancelled;
            return true;
        }

        internal RechargeCheckpoint[] CaptureRecharges(double now)
        {
            ApplyMortarRecoveryProgress(now);
            // Checkpoints store time remaining, so settle due charges before that value is clamped to zero.
            AdvanceExistingRecharges(now);
            var rows = new List<RechargeCheckpoint>();
            foreach (var pair in recharges) rows.Add(pair.Value.Capture(pair.Key.Id, now));
            rows.Sort((a, b) => StringComparer.Ordinal.Compare(a.id, b.id));
            return rows.ToArray();
        }

        internal PendingSquadAction[] CaptureDeferred(double now)
        {
            var rows = new List<PendingSquadAction>();
            if (current != null)
            {
                var row = Describe(current);
                row.stage = timing != null ? 3 : preparing ? 2 : walking ? 1 : 0;
                row.remaining = preparing ? CheckpointNumber.Remaining(prepareUntil, now) : 0;
                row.preparedRank = row.stage >= 2 ? preparedRankIndex : 0;
                if (row.stage == 1)
                {
                    row.approachAnchor = approachAnchor;
                    row.approachAge = CheckpointNumber.Remaining(now, approachProgressAt);
                    row.approachDistance = float.IsFinite(approachRemaining) ? approachRemaining : -1;
                }
                timing?.Capture(row, now);
                rows.Add(row);
            }
            foreach (var request in pending) rows.Add(Describe(request));
            return rows.ToArray();
        }

        private static PendingSquadAction Describe(Request request) => new()
        {
            kind = request.ObjectiveId != null ? "objective" : request.PointContact != null ? "boarding" :
                request.ClearsGroundSupply ? "clear-supply" : request.Supply != null ? "world" : request.Recover != null ? "recovery" :
                request.Skill != null ? "skill" : "move",
            skill = request.Skill?.Id, supportActionId = request.SupportActionId, targetUnit = request.Target.Ally?.InstallationOwner?.UnitId,
            targetGeneration = request.Target.CapturedLifeGeneration,
            targetWorld = request.Supply?.EntityId.ToString("N") ?? request.Target.Structure?.EntityId.ToString("N") ??
                request.Target.Monster?.WorldEntityId.ToString("N") ?? request.Target.PlacementMarkerId,
            targetRevision = request.SupplyRevision,
            targetObjective = request.ObjectiveId,
            point = request.Supply != null ? request.Supply.Position : request.Target.Structure != null
                ? request.Target.Structure.transform.position : request.Target.Point,
            yaw = request.Target.Yaw, supplyRequestedPoint = request.Target.SupplyRequestedPoint,
            supplyBundles = request.Target.SupplyBundles?.ToArray(),
            supplyQuantities = request.Target.SupplyQuantities?.ToArray()
        };
        internal Vector3? VisualPoint(double now) =>
            current?.Skill?.Delivery == SkillDelivery.VisualTravel && timing?.Complete == false ? timing.VisualPosition(now) : null;

        internal bool BlocksNewSkill(SkillDefinition skill)
        {
            if (skill?.Implemented != true || skill.Passive || !actor.ActiveSkillSuppressed) return false;

            // Turning off an active support effect does not start a new one.
            return !(skill == ClassSkills.BioProtection && actor.BioProtectionActive ||
                skill == ClassSkills.LogisticsSupplyShare && actor.SupplyShareEnabled ||
                skill == ClassSkills.ReconStealth && actor.StealthEnabled ||
                skill == ClassSkills.ItemRadar && actor.ItemRadarActive);
        }

        internal (SkillResult Status, int Energy, int Charges, int Maximum, double Seconds) Read(SkillDefinition skill, double now)
        {
            if (skill?.Implemented != true) return (SkillResult.Unsupported, 0, 0, 0, 0);
            if (!skill.TryRank(unit.Progression, out var data) ||
                (skill.Id == ClassSkills.PyroReleaseId && unit.Progression.SkillRank(GrowthSkill.Q) == 0))
                return (SkillResult.Locked, 0, 0, 0, 0);
            if (skill.Id == ClassSkills.StaticSupportId) actor.AdvanceStaticSupport(now);
            if (skill.Passive) return (SkillResult.None, 0, 0, 0, 0);
            bool silenced = BlocksNewSkill(skill);
            if (!silenced && (skill.Id == ClassSkills.TankSupportSummonId && actor.HasTankSupport ||
                skill.Id == ClassSkills.StaticSupportId && actor.HasStaticSupport(now)))
                return (SkillResult.Blocked, EnergyCost(skill, data, now), 0, data.Charges, 0);
            var state = Recharge(skill, data, now);
            int energy = skill == ClassSkills.CreatureLink && actor.HasActiveCreatureLink ? 0 : EnergyCost(skill, data, now);
            return (!CanAct ? SkillResult.Blocked : silenced ? SkillResult.Silenced :
                !state.CanSpend(now) ? SkillResult.Cooldown :
                actor.Energy < energy || (skill == ClassSkills.BioProtection && !actor.BioProtectionActive && actor.Energy <= 0) ||
                (skill.Id == ClassSkills.ResonanceId && !actor.ResonanceEnabled && actor.Energy <= 0)
                    ? SkillResult.Energy : SkillResult.None, energy,
                state.Count, state.Maximum, Math.Max(0, state.ReadyAt - now));
        }

        internal void QueueMove(Vector3 point, Func<Vector3, float, bool> move)
        {
            MarkManualOrder();
            pending.Enqueue(new Request { Target = new SkillTarget(point), Move = move });
            Result = SkillResult.Queued;
        }

        internal SkillResult QueueRecovery(SkillTarget target, bool append, double now,
            Func<Vector3, float, bool> move, Func<Combatant, bool> recover)
        {
            MarkManualOrder();
            if (!CanAct || unit.Navigation.TankSeat != null) return Fail(SkillResult.Blocked);
            if (!append) actor.SetOrder(Order.Stop);
            LastFailure = SkillResult.None;
            pending.Enqueue(new Request { Target = target, Move = move, Recover = recover });
            Result = SkillResult.Queued;
            Advance(now);
            return Result;
        }

        internal SkillResult QueuePointContact(Vector3 point, float radius, bool append, double now,
            Func<Vector3, float, bool> move, Func<SkillResult> contact,
            string objectiveId = null, Action<SkillResult> report = null)
        {
            MarkManualOrder();
            if (!CanAct || unit.Navigation.TankSeat != null)
            {
                report?.Invoke(SkillResult.Blocked);
                return Fail(SkillResult.Blocked);
            }
            if (!append) actor.SetOrder(Order.Stop);
            LastFailure = SkillResult.None;
            pending.Enqueue(new Request
            {
                Target = new SkillTarget(point), ContactRadius = radius, Move = move, PointContact = contact,
                ObjectiveId = objectiveId, ReportObjective = report
            });
            Result = SkillResult.Queued;
            if (append) report?.Invoke(Result);
            Advance(now);
            return Result;
        }

        internal void QueueSupply(SupplyCrate supply, int revision, bool append, double now, Func<Vector3, float, bool> move,
            Func<SupplyActionResult> take, Action<SupplyActionResult> report, bool clearGroundSupply = false)
        {
            MarkManualOrder();
            if (!CanAct || unit.Navigation.TankSeat != null)
            {
                report(SupplyActionResult.ActionBlocked);
                return;
            }

            if (!append) actor.SetOrder(Order.Stop);
            LastFailure = SkillResult.None;
            pending.Enqueue(new Request
            {
                Supply = supply, SupplyRevision = revision, Move = move, TakeSupply = take,
                ReportSupply = report, ClearsGroundSupply = clearGroundSupply
            });
            Result = SkillResult.Queued;
            // The direct supply order completes from the simulation update, even at contact.
            if (clearGroundSupply) return;
            if (append) report(SupplyActionResult.PickupQueued);
            Advance(now);
        }

        internal SkillResult Submit(SkillDefinition skill, SkillTarget target, bool append, double now, Func<Vector3, float, bool> move)
        {
            if (unit.Navigation.TankSeat != null) return Fail(SkillResult.Blocked);
            if (skill == ClassSkills.SniperModeSelector)
            {
                var readiness = Read(skill, now).Status;
                if (readiness != SkillResult.None) return Fail(readiness);
                return actor.SelectSniperSpecialMode(target.SpecialMode) ? SkillResult.Applied : Fail(SkillResult.InvalidTarget);
            }

            if (skill == ClassSkills.EngineerCompanion)
            {
                var readiness = Read(skill, now).Status;
                if (readiness != SkillResult.None) return Fail(readiness);
                if (!actor.CanCreateEngineerCompanion(target.CompanionRole)) return Fail(SkillResult.NoBenefit);
                append = false;
            }

            if (skill == SkillCatalog.SelfAid || skill?.Id == SkillCatalog.GroupFirstAidId || skill == ClassSkills.BioProtection ||
                skill == ClassSkills.InfiltrationFloorMove || skill == ClassSkills.RifleFocus || skill == ClassSkills.MarkerRecovery ||
                skill == ClassSkills.CreatureLink ||
                skill?.Id is ClassSkills.InfiltrationPhaseId or ClassSkills.OverchargeId or ClassSkills.PyroReleaseId or
                    ClassSkills.MutationFrenzyId or ClassSkills.MarksmanFocusId or ClassSkills.MarksmanAuraId or ClassSkills.GrenadierAccelerationId or ClassSkills.ResonanceId or ClassSkills.MortarPulseId or ClassSkills.MortarRecoveryId or ClassSkills.GrenadierSequenceId ||
                ClassSkills.TimedCreatureAreaRole(skill?.Id) != null ||
                skill?.Id is ClassSkills.SurveyFacilityId or ClassSkills.TankSupportSummonId or ClassSkills.TankSupportRepairId or
                    ClassSkills.StaticSupportId or ClassSkills.ManaPracticeId or ClassSkills.CreatureDisruptionId)
            {
                if (!skill.TryRank(unit.Progression, out var rank)) return Fail(SkillResult.Locked);
                if (!append)
                {
                    var readiness = Read(skill, now).Status;
                    if (readiness != SkillResult.None) return Fail(readiness);
                    if (skill.HasBenefit?.Invoke(actor, target, rank) == false)
                        return Fail(skill == ClassSkills.InfiltrationFloorMove ||
                            skill.Id is ClassSkills.InfiltrationPhaseId or ClassSkills.OverchargeId or ClassSkills.MortarPulseId or ClassSkills.GrenadierSequenceId ||
                            ClassSkills.TimedCreatureAreaRole(skill.Id) != null
                            ? SkillResult.InvalidTarget : SkillResult.NoBenefit);
                }
            }

            if (skill?.Id == ClassSkills.ResurrectionId && skill.TryRank(unit.Progression, out _) &&
                target.Resolve(SkillTargetKind.Corpse, actor, out _) &&
                actor.HasRevivalReservation(skill, target.Ally, includeOwnOrders: append))
                return Fail(SkillResult.InvalidTarget);

            if (skill == ClassSkills.ReconLeap && !append)
            {
                // A rejected landing must leave the current support or move order intact.
                var readiness = Read(skill, now).Status;
                if (readiness != SkillResult.None) return readiness;
                if (!skill.TryRank(unit.Progression, out var rank) || !target.Resolve(skill.Target, actor, out var point))
                    return SkillResult.InvalidTarget;
                if (!actor.CanStartReconLeap(point, rank.Range)) return SkillResult.NoBenefit;
                if (!actor.CanLandReconLeap(point, rank.Range)) return SkillResult.InvalidTarget;
            }

            // Targeted actions must be learned before accepting a command.
            if (skill?.Target is SkillTargetKind.MapPoint or SkillTargetKind.Monster &&
                !skill.TryRank(unit.Progression, out _))
                return Fail(SkillResult.Locked);
            MarkManualOrder();
            if (skill?.Implemented != true) return Fail(SkillResult.Unsupported);
            if (skill.Passive) return skill.TryRank(unit.Progression, out _) ? SkillResult.None : Fail(SkillResult.Locked);
            if (!CanAct) return Fail(SkillResult.Blocked);
            if (BlocksNewSkill(skill)) return Fail(SkillResult.Silenced);
            if (!append)
            {
                LastFailure = SkillResult.None;
                Cancel();
                if (skill != SkillCatalog.SelfAid || !actor.OrdinaryTravelInProgress)
                    actor.SetOrder(Order.Stop);
            }
            pending.Enqueue(new Request
            {
                Skill = skill, Target = target, Move = move,
                AlongsideOrdinaryTravel = !append && skill == SkillCatalog.SelfAid
            });
            Result = SkillResult.Queued;
            Advance(now);
            return Result;
        }

        internal bool HasReservedTreatment(SkillDefinition skill, Combatant patient)
        {
            if (Matches(current)) return true;
            foreach (var request in pending)
                if (Matches(request)) return true;
            return false;

            bool Matches(Request request) => request?.Skill == skill &&
                (request.Target.Ally == null ? actor == patient : request.Target.Ally == patient && request.Target.IsCurrent(actor));
        }

        internal bool HasReservedFacilityRepair(InstalledStructure facility)
        {
            if (IsFacilityRepair(current, facility)) return true;
            foreach (var request in pending)
                if (IsFacilityRepair(request, facility)) return true;
            return false;
        }

        private static bool IsFacilityRepair(Request request, InstalledStructure facility) =>
            request?.Skill == ClassSkills.InstallationRepair && request.Target.Structure == facility;

        internal void CancelFacilityRepair(InstalledStructure facility)
        {
            bool interrupted = IsFacilityRepair(current, facility);
            if (interrupted)
            {
                if (walking) actor.ApplyOrder(Order.Stop, null);
                InterruptCurrent();
            }

            bool removed = interrupted;
            for (int remaining = pending.Count; remaining > 0; remaining--)
            {
                var request = pending.Dequeue();
                if (IsFacilityRepair(request, facility)) removed = true;
                else pending.Enqueue(request);
            }

            if (removed && (interrupted || Pending == 0)) Result = SkillResult.Cancelled;
        }

        internal bool CanReachSkillNow(SkillDefinition skill, SkillTarget target, SkillRankData rank) =>
            target.Resolve(skill.Target, actor, out var point) && InSkillRange(skill, target, point, rank);

        private bool InSkillRange(SkillDefinition skill, SkillTarget target, Vector3 point, SkillRankData rank) =>
            UnitCommand.IsFacilityApproach(skill) ? actor.CanWorkOnFacilitySkill(skill, target) :
                (skill.Target is SkillTargetKind.Installation or SkillTargetKind.MapPoint or SkillTargetKind.Monster || skill.Id == ClassSkills.RadioSupplyId ||
                    (actor.transform.position - point).sqrMagnitude <= rank.Range * rank.Range) &&
                (!skill.RequiresContact || target.Ally == null || target.Ally == actor || actor.CanReachUnitSupport(point));

        internal bool TryApplyAutomaticMedicine(SkillDefinition skill, SkillTarget target, MedicalReserve reserve, double now)
        {
            if ((skill != ClassSkills.FirstAid && skill != ClassSkills.InfectionTreatment && skill != SkillCatalog.SelfAid) ||
                (skill.Apply == null && skill.ApplyPresentedSupport == null) ||
                skill.Delivery != SkillDelivery.Instant || Time.timeScale <= 0 || !CanAct ||
                actor.ActiveSkillSuppressed || Pending != 0 ||
                HandledManualOrderThisFrame || (skill == ClassSkills.InfectionTreatment && target.Ally?.IsInfected != true) ||
                !skill.TryRank(unit.Progression, out var rank) || rank.Preparation != 0 ||
                !CanReachSkillNow(skill, target, rank) || skill.HasBenefit?.Invoke(actor, target, rank) != true ||
                !AutoMedicineRules.CanSpend(reserve, actor.Energy, actor.MaximumEnergy, EnergyCost(skill, rank, now)))
                return false;
            var recharge = Recharge(skill, rank, now);
            if (!recharge.CanSpend(now)) return false;
            if (skill.ApplyPresentedSupport != null)
            {
                var request = new Request { Skill = skill, Target = target };
                ShowSupportPhase(request, SupportActionPhase.Preparing);
                bool applied = skill.ApplyPresentedSupport(actor, target, rank) && SpendSkill(skill, rank, recharge, now);
                FinishSupportPresentation(applied ? SupportActionPhase.Completed : SupportActionPhase.Interrupted, now);
                return applied;
            }

            if (!SpendSkill(skill, rank, recharge, now)) return false;
            skill.Apply(actor, target, rank);
            return true;
        }

        internal void RestoreRecharges(IReadOnlyDictionary<string, SkillRecharge> saved)
        {
            foreach (var pair in saved) recharges.Add(SkillCatalog.Assigned(actor.ClassRole, pair.Key), pair.Value);
        }

        internal bool RestoreRequest(PendingSquadAction saved, double now, Combatant ally, Combatant monster, InstalledStructure structure,
            SupplyCrate crate, Func<Vector3, float, bool> move, Func<Combatant, bool> recover, Func<SkillResult> pointContact,
            float contactRadius, Func<SupplyActionResult> take, Action<SupplyActionResult> report, bool resumedPath,
            Action<SkillResult> reportObjective)
        {
            var skill = SkillCatalog.Assigned(actor.ClassRole, saved.skill);
            if (saved.kind == "skill" && skill?.Implemented != true)
            {
                Fail(SkillResult.Unsupported);
                return false;
            }
            var supplyQuantities = saved.supplyQuantities?.ToArray();
            if (ClassSkills.IsLogisticsConsumable(skill?.Id) && (supplyQuantities == null || supplyQuantities.Length == 0))
            {
                if (!LogisticsSupplyBundle.Valid(skill.Investment, saved.supplyBundles, null))
                {
                    Fail(SkillResult.InvalidTarget);
                    return false;
                }
                supplyQuantities = LogisticsSupplyBundle.CaptureQuantities(skill.Investment);
            }

            var supplyBundles = skill?.Id == ClassSkills.RadioSupplyId
                ? actor.RestoreRadioSupplies(saved.supplyBundles) : saved.supplyBundles?.ToArray();
            if (skill?.Id == ClassSkills.RadioSupplyId && supplyBundles == null)
            {
                Fail(SkillResult.InvalidTarget);
                return false;
            }

            var request = new Request
            {
                Skill = skill, Target = new SkillTarget(saved.point, ally, saved.yaw, structure, monster,
                    supplyRequestedPoint: saved.supplyRequestedPoint, supplyBundles: supplyBundles,
                    supplyQuantities: supplyQuantities, placementMarkerId: skill == ClassSkills.MarkerRecovery ? saved.targetWorld : null),
                SupportActionId = string.IsNullOrEmpty(saved.supportActionId) ? null : saved.supportActionId,
                Supply = crate, SupplyRevision = saved.targetRevision, Move = move,
                ClearsGroundSupply = saved.kind == "clear-supply",
                Recover = recover, PointContact = pointContact, ContactRadius = contactRadius,
                TakeSupply = take, ReportSupply = report, ObjectiveId = string.IsNullOrEmpty(saved.targetObjective) ? null : saved.targetObjective, ReportObjective = reportObjective
            };
            if ((!string.IsNullOrEmpty(saved.targetUnit) && (ally == null || ally.LifeGeneration != saved.targetGeneration)) ||
                (skill?.Target == SkillTargetKind.Monster && (monster == null || monster.LifeGeneration != saved.targetGeneration)) ||
                ((saved.kind is "world" or "clear-supply") && (crate == null || crate.Revision != saved.targetRevision ||
                    (saved.kind == "clear-supply" && crate.Position != saved.point))) ||
                (saved.kind is "boarding" or "objective" && pointContact == null) ||
                (saved.kind == "recovery" && !request.Target.Resolve(SkillTargetKind.Corpse, actor, out _)) ||
                (skill == ClassSkills.MarkerRecovery && !actor.CanRecoverDemolitionMarker(request.Target)) ||
                (skill != null && !request.Target.Resolve(skill.Target, actor, out _)))
            {
                Fail(SkillResult.InvalidTarget);
                return false;
            }

            if (saved.stage >= 2)
            {
                if (skill == null || saved.preparedRank is < 1 or > 4 ||
                    saved.preparedRank > unit.Progression.SkillRank(skill.Investment) ||
                    !skill.TryGetRank(saved.preparedRank, out preparedRank))
                    throw new InvalidOperationException("Unsupported prepared skill in checkpoint.");
                current = request;
                preparedRankIndex = saved.preparedRank;
                preparing = true;
                prepareUntil = now + saved.remaining;
                if (saved.stage == 3)
                    timing = SkillTiming.Restore(skill.Delivery, preparedRank, saved, now);
                Result = saved.stage == 3 ? SkillResult.Active : SkillResult.Preparing;
                ShowSupportPhase(request, SupportActionPhase.Preparing, preparedRank.Preparation, restoring: true);
            }
            else if (resumedPath)
            {
                current = request;
                walking = true;
                approachAnchor = saved.approachAnchor;
                approachProgressAt = now - saved.approachAge;
                approachRemaining = saved.approachDistance < 0 ? float.PositiveInfinity : saved.approachDistance;
                Result = SkillResult.Moving;
                if (skill != null) ShowSupportPhase(request, SupportActionPhase.Approaching, restoring: true);
            }
            else
            {
                pending.Enqueue(request);
                if (LastFailure == SkillResult.None) Result = SkillResult.Queued;
            }
            return true;
        }

        private bool CanAct => actor.CanUseSkill && !unit.HasExtracted;

        internal void Advance(double now)
        {
            if (pumping) return;
            pumping = true;
            try
            {
                AdvanceCooldowns(now);

                if (!CanAct)
                {
                    if (Cancel()) Fail(SkillResult.Blocked);
                    return;
                }
                // A normal move already in progress is the first order when Shift appends a skill or destination.
                if (current == null && actor.Current == Order.Move && unit.Navigation.HasDestination &&
                    !(actor.OrdinaryTravelInProgress && pending.TryPeek(out var next) && next.AlongsideOrdinaryTravel))
                {
                    if (!unit.Navigation.PathFinished(out _)) return;
                    if (pending.Count > 0) actor.ApplyOrder(Order.Stop, null);
                }
                for (int remaining = pending.Count + 1; remaining > 0; remaining--)
                {
                    if (current == null && !pending.TryDequeue(out current)) return;
                    if (!AdvanceCurrent(now)) return;
                    // Point contact can complete boarding and clear the order while the callback is running.
                    bool startedFloorMove = current?.Skill == ClassSkills.InfiltrationFloorMove && Result == SkillResult.Applied;
                    FinishSupportPresentation(SupportActionPhase.Interrupted, now);
                    current = null;
                    preparing = walking = false;
                    timing = null;
                    if (startedFloorMove) return;
                }
            }
            finally { pumping = false; }
        }

        internal void AdvanceCooldowns(double now)
        {
            ApplyMortarRecoveryProgress(now);
            var selfAid = SkillCatalog.Resolve(unit.DeploymentMember?.RoleId, GrowthSkill.Q, true);
            if (selfAid != null && !recharges.ContainsKey(selfAid) && selfAid.TryRank(unit.Progression, out var initialRank))
                Recharge(selfAid, initialRank, now);
            AdvanceExistingRecharges(now);
        }

        private void AdvanceExistingRecharges(double now)
        {
            foreach (var pair in recharges)
                if (pair.Key.TryRank(unit.Progression, out var rank))
                    pair.Value.Update(now, actor.EffectiveCharges(pair.Key, rank.Charges), CooldownFor(pair.Key, rank, now));
        }

        private bool AdvanceRecovery(double now)
        {
            if (!current.Target.Resolve(SkillTargetKind.Corpse, actor, out var point))
            {
                if (walking) actor.ApplyOrder(Order.Stop, null);
                Fail(SkillResult.InvalidTarget);
                return true;
            }
            if (!UnitInventory.InTransferRange(actor.transform.position, point) || !actor.CanReachUnitSupport(point))
                return WaitForApproach(point, UnitInventory.TransferDistance, now);
            actor.ApplyOrder(Order.Stop, null);
            if (current.Recover(current.Target.Ally)) Result = SkillResult.Applied;
            else Fail(SkillResult.NoLoot);
            return true;
        }

        // True means the request failed and the next order can advance, false means we are still moving.
        private bool WaitForApproach(Vector3 destination, float range, double now)
        {
            if (walking)
            {
                bool finished = unit.Navigation.PathFinished(out _);
                float drift = (destination - approachAnchor).sqrMagnitude;
                if (drift <= (finished ? .0004f : .25f))
                {
                    if (!finished && HasApproachProgress(now)) return false;
                    return RejectCurrent(SkillResult.NoPath);
                }
            }
            preparing = false;
            if (current.Move == null || !current.Move(destination, range))
            {
                if (walking) actor.ApplyOrder(Order.Stop, null);
                Fail(SkillResult.NoPath);
                return true;
            }
            approachAnchor = destination;
            approachRemaining = float.PositiveInfinity;
            approachProgressAt = now;
            Result = SkillResult.Moving;
            walking = true;
            if (current.Skill != null) ShowSupportPhase(current, SupportActionPhase.Approaching);
            return false;
        }

        private bool HasApproachProgress(double now)
        {
            var agent = unit.Navigation.Agent;
            float remaining = agent.remainingDistance;
            if (agent.pathPending || remaining < approachRemaining - .02f)
            {
                approachRemaining = remaining;
                approachProgressAt = now;
            }
            return now - approachProgressAt < ApproachStallSeconds;
        }

        private bool AdvanceSupply(double now)
        {
            var result = current.TakeSupply();
            // Recheck capacity before committing to an approach. The actual transfer still checks it on arrival.
            if (!current.ClearsGroundSupply && result == SupplyActionResult.NoCrateInRange && !walking &&
                current.Supply.PickupCapacity(unit.Inventory) == 0)
                result = SupplyActionResult.InventoryFull;

            if (result == SupplyActionResult.NoCrateInRange)
            {
                bool alreadyApproaching = walking;
                if (WaitForApproach(current.Supply.Position, current.Supply.PickupDistance, now))
                {
                    current.ReportSupply(SupplyActionResult.PickupUnreachable);
                    return true;
                }
                if (!alreadyApproaching) current.ReportSupply(current.ClearsGroundSupply
                    ? SupplyActionResult.ApproachingGroundSupplyClear : SupplyActionResult.ApproachingPickup);
                return false;
            }

            if (walking) actor.ApplyOrder(Order.Stop, null);
            if (result is SupplyActionResult.Collected or SupplyActionResult.GroundSupplyCleared) Result = SkillResult.Applied;
            else Fail(result == SupplyActionResult.EmptyCrate ? SkillResult.InvalidTarget : SkillResult.NoLoot);
            current.ReportSupply(result);
            return true;
        }

        private bool AdvancePointContact(double now)
        {
            var request = current;
            var result = request.PointContact();
            if (result == SkillResult.Moving)
            {
                bool alreadyWalking = walking;
                bool finished = WaitForApproach(request.Target.Point, request.ContactRadius, now);
                if (finished || !alreadyWalking) request.ReportObjective?.Invoke(Result);
                return finished;
            }

            if (walking && (result != SkillResult.Applied || request.ObjectiveId != null))
                actor.ApplyOrder(Order.Stop, null);
            if (result == SkillResult.Applied) Result = result;
            else Fail(result);
            request.ReportObjective?.Invoke(result);
            return true;
        }

        private bool AdvanceCurrent(double now)
        {
            if (current.Supply != null) return AdvanceSupply(now);
            if (current.Recover != null) return AdvanceRecovery(now);
            if (current.PointContact != null) return AdvancePointContact(now);
            var skill = current.Skill;
            if (skill == null)
            {
                if (!walking)
                {
                    if (!current.Move(current.Target.Point, 0)) { Fail(SkillResult.NoPath); return true; }
                    walking = true;
                    Result = SkillResult.Moving;
                }
                if (!unit.Navigation.PathFinished(out bool arrived)) return false;
                actor.ApplyOrder(Order.Stop, null);
                if (!arrived)
                {
                    Fail(SkillResult.NoPath);
                    return true;
                }

                // Adjacent duplicates are already satisfied by this arrival.
                while (pending.TryPeek(out var next) && IsPlainMove(next) && next.Target.Point.Equals(current.Target.Point))
                    pending.Dequeue();
                Result = SkillResult.Applied;
                return true;
            }

            // Approaching is still a reservation. An action already preparing or running may finish.
            if (!preparing && timing == null && BlocksNewSkill(skill)) return RejectCurrent(SkillResult.Silenced);

            SkillRankData rank = default;
            if (timing == null && !skill.TryRank(unit.Progression, out rank)) return RejectCurrent(SkillResult.Locked);
            if (!current.Target.Resolve(skill.Target, actor, out Vector3 destination))
            {
                if (walking) actor.ApplyOrder(Order.Stop, null);
                Fail(SkillResult.InvalidTarget);
                return true;
            }
            if (timing != null)
            {
                if (skill.StopsOnMovement && timing.HasMoved(actor.transform.position))
                    return RejectCurrent(SkillResult.Cancelled);
                timing.Advance(now, () =>
                {
                    if (skill.ApplyPresentedSupport == null) skill.Apply?.Invoke(actor, current.Target, preparedRank);
                    else
                    {
                        bool applied = skill.ApplyPresentedSupport(actor, current.Target, preparedRank);
                        FinishSupportPresentation(applied ? SupportActionPhase.Completed : SupportActionPhase.Interrupted, now);
                    }
                });
                if (!timing.Complete) return false;
                Result = SkillResult.Applied;
                return true;
            }

            if (skill.Id == ClassSkills.StaticSupportId)
            {
                actor.AdvanceStaticSupport(now);
                if (actor.HasStaticSupport(now)) return RejectCurrent(SkillResult.Blocked);
            }
            var recharge = Recharge(skill, rank, now);
            if (preparing) rank = preparedRank;
            if (!recharge.CanSpend(now)) return RejectCurrent(SkillResult.Cooldown);
            if (actor.Energy < EnergyCost(skill, rank, now)) return RejectCurrent(SkillResult.Energy);
            if (UnitCommand.IsFacilityApproach(skill) && !actor.CanTargetFacilitySkill(skill, current.Target, now))
                return RejectCurrent(SkillResult.InvalidTarget);
            if (skill.HasBenefit?.Invoke(actor, current.Target, rank) == false) return RejectCurrent(SkillResult.NoBenefit);

            if (!InSkillRange(skill, current.Target, destination, rank))
                return WaitForApproach(destination, rank.Range, now);
            if (walking)
            {
                actor.ApplyOrder(Order.Stop, null);
                walking = false;
            }
            if (!preparing)
            {
                actor.CancelMagazineAction();
                if (skill != SkillCatalog.SelfAid || !actor.OrdinaryTravelInProgress)
                    actor.ApplyOrder(Order.Stop, null);
                preparing = true;
                preparedRank = rank;
                preparedRankIndex = unit.Progression.SkillRank(skill.Investment);
                prepareUntil = now + rank.Preparation;
                Result = SkillResult.Preparing;
                ShowSupportPhase(current, SupportActionPhase.Preparing, rank.Preparation);
            }
            if (now < prepareUntil) return false;
            // The just-placed network must not discount the cast that creates it.
            double? cooldownBeforePlacement = skill.Id == ClassSkills.RadioNetworkId ? CooldownFor(skill, rank, now) : null;
            if (skill.TryCommit?.Invoke(actor, current.Target, rank) == false) return RejectCurrent(SkillResult.InvalidTarget);
            if (!SpendSkill(skill, rank, recharge, now, cooldownBeforePlacement)) { Fail(SkillResult.Energy); return true; }
            if (skill.TryCommit != null)
            {
                FinishSupportPresentation(SupportActionPhase.Completed, now);
                Result = SkillResult.Applied;
                return true;
            }
            timing = new SkillTiming(skill.Delivery, rank, now, actor.transform.position, destination);
            Result = SkillResult.Active;
            return AdvanceCurrent(now);
        }

        private bool SpendSkill(SkillDefinition skill, SkillRankData rank, SkillRecharge recharge, double now, double? cooldown = null)
        {
            if (!actor.PaySkillEnergy(BaseEnergyCost(skill, rank), now)) return false;
            if (skill.Id is not (ClassSkills.TankSupportSummonId or ClassSkills.StaticSupportId or ClassSkills.CreatureLinkId))
                recharge.Spend(now, cooldown ?? CooldownFor(skill, rank, now), skill.UseLock);
            actor.RecordUse(skill.Id, skill: true);
            return true;
        }

        internal void BeginSupportCooldown(SkillDefinition skill, double now)
        {
            if (!skill.TryRank(unit.Progression, out var rank)) return;
            var recharge = Recharge(skill, rank, now);
            if (recharge.CanSpend(now)) recharge.Spend(now, CooldownFor(skill, rank, now));
        }

        private bool RejectCurrent(SkillResult reason)
        {
            if (walking) actor.ApplyOrder(Order.Stop, null);
            Fail(reason);
            return true;
        }

        private int BaseEnergyCost(SkillDefinition skill, SkillRankData rank) =>
            (skill.Id is ClassSkills.SurveyFacilityId or ClassSkills.ManaPracticeId or ClassSkills.CreatureDisruptionId) &&
                actor.ClassRole == DevelopmentRoleCatalog.ElectronicWarfareRoleId
                ? ClassSkills.SurveyFacilityRules.DiscountedEnergy(rank.Energy, unit.Progression.SkillRank(GrowthSkill.Q))
                : rank.Energy;

        internal int EnergyCost(SkillDefinition skill, SkillRankData rank, double now) =>
            actor.SkillEnergyCost(BaseEnergyCost(skill, rank), now);

        internal double CooldownFor(SkillDefinition skill, SkillRankData rank, double now)
        {
            double traitFactor = UsesOrdinarySupportCooldown(skill.Id) || ClassSkills.IsLogisticsSupply(skill.Id)
                ? actor.RunTraits?.SupportCooldownMultiplier ?? 1 : 1;
            if (ClassSkills.IsLogisticsSupply(skill.Id) && unit.Progression.SkillRank(GrowthSkill.Training) >= ClassSkills.LogisticsCooldownTrainingRank)
                traitFactor *= ClassSkills.LogisticsTrainedCooldownFactor;
            int training = unit.Progression.SkillRank(GrowthSkill.Training);
            double cooldown = skill.Id switch
            {
                ClassSkills.SurveyFacilityId => ClassSkills.SurveyFacilityRules.CooldownAtTrainingRank(training),
                ClassSkills.StaticSupportId => ClassSkills.StaticSupportRules.CooldownAtTrainingRank(training),
                ClassSkills.DemolitionPlacementWId or ClassSkills.DemolitionPlacementEId => SkillCatalog.DemolitionTraining.RechargeAt(training),
                ClassSkills.OverchargeId when training >= ClassSkills.OverchargeTrainingRank =>
                    Math.Max(1, rank.Cooldown - SkillCatalog.OverchargeTrainingCooldownReduction),
                ClassSkills.MutationFrenzyId when training >= ClassSkills.MutationMasteryRank =>
                    Math.Max(1, rank.Cooldown - SkillCatalog.MutationFrenzyTrainingCooldownReduction),
                ClassSkills.TankSupportSummonId or ClassSkills.TankSupportRepairId =>
                    ClassSkills.TankSupportRules.CooldownAtTrainingRank(skill.Investment, training),
                _ => rank.Cooldown
            };
            if (skill == ClassSkills.SniperFocusedStatus && training >= ClassSkills.SniperMasteryRank)
                cooldown = ClassSkills.SniperMasteryRecharge(cooldown);
            return cooldown > 0
                ? Math.Max(1, actor.EffectiveSkillCooldown(cooldown) * actor.SkillCooldownFactorAt(now) * traitFactor)
                : 0;
        }

        private static bool UsesOrdinarySupportCooldown(string id) => id is
            "self-aid" or SkillCatalog.GroupFirstAidId or ClassSkills.FirstAidId or "medic-infection-aid" or
            ClassSkills.MedicStimulantId or ClassSkills.RifleStimulantId or ClassSkills.PyroMovementId or
            ClassSkills.ResurrectionId or ClassSkills.ReconRadarId or ClassSkills.ReconLeapId or
            "engineer-barricade" or ClassSkills.EngineerCompanionId or ClassSkills.RadioNetworkId or "radio-map-survey" or
            ClassSkills.RadioSupplyId or ClassSkills.SupplyScanId or ClassSkills.SurveyFacilityId or ClassSkills.ManaPracticeId or
            ClassSkills.TankSupportSummonId or ClassSkills.TankSupportRepairId or ClassSkills.StaticSupportId or
            ClassSkills.CreatureDisruptionId or ClassSkills.InfiltrationPhaseId or ClassSkills.InfiltrationFieldId or ClassSkills.PlasmaStormId or ClassSkills.OverchargeId or ClassSkills.MutationFrenzyId or ClassSkills.MarksmanFocusId or ClassSkills.MarksmanAuraId or ClassSkills.GrenadierSlowAreaId or ClassSkills.GrenadierAccelerationId or ClassSkills.GrenadierSequenceId or ClassSkills.MortarPulseId or ClassSkills.MortarFieldId or ClassSkills.MortarRecoveryId or "training-flare" or "training-binoculars";

        private void ApplyMortarRecoveryProgress(double now)
        {
            double extra = actor.TakeMortarRecoveryProgress(now);
            if (extra <= 0) return;
            foreach (var pair in recharges)
                if (ClassSkills.UsesMortarRadius(pair.Key.Id)) pair.Value.AdvanceExtra(now, extra);
        }

        private SkillRecharge Recharge(SkillDefinition skill, SkillRankData data, double now)
        {
            ApplyMortarRecoveryProgress(now);
            if (!recharges.TryGetValue(skill, out var recharge))
            {
                recharge = new SkillRecharge();
                recharges.Add(skill, recharge);
            }
            int? initialCharges = skill == ClassSkills.SniperFocusedStatus ? data.Charges : null;
            recharge.Update(now, actor.EffectiveCharges(skill, data.Charges), CooldownFor(skill, data, now), initialCharges);
            return recharge;
        }

        private SkillResult Fail(SkillResult reason) => Result = LastFailure = reason;

        internal void ReduceRemainingCooldown(SkillDefinition definition, double now, double multiplier)
        {
            if (recharges.TryGetValue(definition, out var recharge)) recharge.ScaleRemaining(now, multiplier);
        }

        internal void CancelObjective(string id)
        {
            Action<SkillResult> report = null;
            bool interrupted = current?.ObjectiveId == id;
            if (interrupted)
            {
                report = current.ReportObjective;
                if (walking) actor.ApplyOrder(Order.Stop, null);
                InterruptCurrent();
            }

            bool removed = interrupted;
            for (int remaining = pending.Count; remaining > 0; remaining--)
            {
                var request = pending.Dequeue();
                if (request.ObjectiveId == id)
                {
                    removed = true;
                    report ??= request.ReportObjective;
                }
                else pending.Enqueue(request);
            }

            if (!removed) return;
            if (interrupted || Pending == 0) Result = SkillResult.Cancelled;
            report?.Invoke(SkillResult.Cancelled);
        }

        internal bool Cancel(bool preserveSelfAid = false)
        {
            bool keepCurrent = preserveSelfAid && current?.Skill == SkillCatalog.SelfAid;
            bool hadOrder = pending.Count > 0 || (!keepCurrent && current != null);
            if (!keepCurrent)
            {
                current?.ReportSupply?.Invoke(SupplyActionResult.PickupCancelled);
                current?.ReportObjective?.Invoke(SkillResult.Cancelled);
            }
            foreach (var request in pending)
            {
                request.ReportSupply?.Invoke(SupplyActionResult.PickupCancelled);
                request.ReportObjective?.Invoke(SkillResult.Cancelled);
            }
            pending.Clear();
            if (!keepCurrent) InterruptCurrent();
            if (hadOrder)
            {
                MarkManualOrder();
                if (!keepCurrent) Result = SkillResult.Cancelled;
            }
            return hadOrder;
        }

        private void InterruptCurrent()
        {
            timing?.Cancel();
            timing = null;
            current = null;
            preparing = walking = false;
            FinishSupportPresentation(SupportActionPhase.Interrupted, Time.timeAsDouble);
        }
    }
}
