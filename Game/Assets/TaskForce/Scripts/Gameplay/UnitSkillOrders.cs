using System;
using System.Collections.Generic;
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
        private bool walking, preparing;
        private SkillTiming timing;
        private bool pumping;

        private sealed class Request
        {
            internal SkillDefinition Skill;
            internal SkillTarget Target;
            internal Func<Vector3, float, bool> Move;
        }

        internal UnitSkillOrders(SquadUnit unit, Combatant actor) { this.unit = unit; this.actor = actor; }
        internal SkillResult Result { get; private set; }
        internal SkillResult LastFailure { get; private set; }
        internal int Pending => pending.Count + (current != null ? 1 : 0);
        internal Vector3? VisualPoint(double now) =>
            current?.Skill?.Delivery == SkillDelivery.VisualTravel && timing?.Complete == false ? timing.VisualPosition(now) : null;

        internal (SkillResult Status, int Energy, int Charges, int Maximum, double Seconds) Read(SkillDefinition skill, double now)
        {
            if (skill == null) return (SkillResult.Unsupported, 0, 0, 0, 0);
            if (!skill.TryRank(unit.Progression, out var data)) return (SkillResult.Locked, 0, 0, 0, 0);
            if (skill.Passive) return (SkillResult.None, 0, 0, 0, 0);
            var state = Recharge(skill, data, now);
            return (!CanAct ? SkillResult.Blocked : state.Count == 0 ? SkillResult.Cooldown :
                actor.Energy < data.Energy ? SkillResult.Energy : SkillResult.None, data.Energy,
                state.Count, state.Maximum, Math.Max(0, state.ReadyAt - now));
        }

        internal void QueueMove(Vector3 point, Func<Vector3, float, bool> move)
        {
            pending.Enqueue(new Request { Target = new SkillTarget(point), Move = move });
            Result = SkillResult.Queued;
        }

        internal SkillResult Submit(SkillDefinition skill, SkillTarget target, bool append, double now, Func<Vector3, float, bool> move)
        {
            if (skill == null) return Fail(SkillResult.Unsupported);
            if (skill.Passive) return skill.TryRank(unit.Progression, out _) ? SkillResult.None : Fail(SkillResult.Locked);
            if (!CanAct) return Fail(SkillResult.Blocked);
            if (!append)
            {
                LastFailure = SkillResult.None;
                Cancel();
                actor.SetOrder(Order.Stop);
            }
            pending.Enqueue(new Request { Skill = skill, Target = target, Move = move });
            Result = SkillResult.Queued;
            Advance(now);
            return Result;
        }

        private bool CanAct => actor.CanUseSkill && !unit.HasExtracted;

        internal void Advance(double now)
        {
            if (pumping) return;
            pumping = true;
            try
            {
                var selfAid = SkillCatalog.Resolve(unit.DeploymentMember?.RoleId, GrowthSkill.Q, true);
                if (selfAid != null && !recharges.ContainsKey(selfAid) && selfAid.TryRank(unit.Progression, out var initialRank))
                    Recharge(selfAid, initialRank, now);
                foreach (var pair in recharges)
                    if (pair.Key.TryRank(unit.Progression, out var rank))
                        pair.Value.Update(now, rank.Charges, Cooldown(rank));

                if (!CanAct)
                {
                    if (Cancel()) Fail(SkillResult.Blocked);
                    return;
                }
                // A normal move already in progress is the first order when Shift appends a skill or destination.
                if (current == null && actor.Current == Order.Move && unit.Navigation.HasDestination)
                {
                    if (!unit.Navigation.PathFinished(out _)) return;
                    if (pending.Count > 0) actor.ApplyOrder(Order.Stop, null);
                }
                for (int remaining = pending.Count + 1; remaining > 0; remaining--)
                {
                    if (current == null && !pending.TryDequeue(out current)) return;
                    if (!AdvanceCurrent(now)) return;
                    current = null;
                    preparing = walking = false;
                    timing = null;
                }
            }
            finally { pumping = false; }
        }

        private bool AdvanceCurrent(double now)
        {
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
                if (!arrived) Fail(SkillResult.NoPath);
                else Result = SkillResult.Applied;
                return true;
            }

            if (!current.Target.Resolve(skill.Target, actor, out Vector3 destination))
            {
                if (walking) actor.ApplyOrder(Order.Stop, null);
                Fail(SkillResult.InvalidTarget);
                return true;
            }
            if (timing != null)
            {
                timing.Advance(now, () => skill.Apply(actor, current.Target, preparedRank));
                if (!timing.Complete) return false;
                Result = SkillResult.Applied;
                return true;
            }

            if (walking)
            {
                bool reachedRange = skill.TryRank(unit.Progression, out var approach) &&
                    Vector3.Distance(actor.transform.position, destination) <= approach.Range;
                if (!reachedRange && !unit.Navigation.PathFinished(out _)) return false;
                actor.ApplyOrder(Order.Stop, null);
                walking = false;
                if (!reachedRange) { Fail(SkillResult.NoPath); return true; }
            }
            if (!skill.TryRank(unit.Progression, out var rank)) { Fail(SkillResult.Locked); return true; }
            var recharge = Recharge(skill, rank, now);
            if (preparing) rank = preparedRank;
            if (recharge.Count == 0) { Fail(SkillResult.Cooldown); return true; }
            if (actor.Energy < rank.Energy) { Fail(SkillResult.Energy); return true; }
            if (skill.HasBenefit?.Invoke(actor, current.Target, rank) == false) { Fail(SkillResult.NoBenefit); return true; }
            if (Vector3.Distance(actor.transform.position, destination) > rank.Range)
            {
                preparing = false;
                if (current.Move == null || !current.Move(destination, rank.Range)) { Fail(SkillResult.NoPath); return true; }
                Result = SkillResult.Moving;
                walking = true;
                return false;
            }
            if (!preparing)
            {
                actor.ApplyOrder(Order.Stop, null);
                preparing = true;
                preparedRank = rank;
                prepareUntil = now + rank.Preparation;
                Result = SkillResult.Preparing;
            }
            if (now < prepareUntil) return false;
            if (rank.Energy > 0 && !actor.TrySpendEnergy(rank.Energy)) { Fail(SkillResult.Energy); return true; }
            recharge.Spend(now, Cooldown(rank));
            timing = new SkillTiming(skill.Delivery, rank, now, actor.transform.position, destination);
            Result = SkillResult.Active;
            return AdvanceCurrent(now);
        }

        private double Cooldown(SkillRankData rank) => rank.Cooldown * actor.SkillCooldownFactor;

        private SkillRecharge Recharge(SkillDefinition skill, SkillRankData data, double now)
        {
            if (!recharges.TryGetValue(skill, out var recharge))
            {
                recharge = new SkillRecharge();
                recharges.Add(skill, recharge);
            }
            recharge.Update(now, data.Charges, Cooldown(data));
            return recharge;
        }

        private SkillResult Fail(SkillResult reason) => Result = LastFailure = reason;

        internal bool Cancel()
        {
            bool hadOrder = Pending > 0;
            pending.Clear();
            timing?.Cancel();
            timing = null;
            current = null;
            preparing = walking = false;
            if (hadOrder) Result = SkillResult.Cancelled;
            return hadOrder;
        }
    }
}
