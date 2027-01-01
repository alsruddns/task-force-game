using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SkillRecharge
    {
        internal int Count { get; private set; }
        internal int Maximum { get; private set; }
        internal double ReadyAt { get; private set; }
        private double useReadyAt;
        internal bool CanSpend(double now) => Count > 0 && now >= useReadyAt;

        internal RechargeCheckpoint Capture(string id, double now) => new()
        {
            id = id, count = Count, maximum = Maximum, remaining = CheckpointNumber.Remaining(ReadyAt, now),
            useLockRemaining = CheckpointNumber.Remaining(useReadyAt, now)
        };

        internal static SkillRecharge FromCheckpoint(RechargeCheckpoint state, double now)
        {
            if (state == null || state.maximum <= 0 || state.count < 0 || state.count > state.maximum ||
                !CheckpointNumber.Time(state.remaining) || !CheckpointNumber.Time(state.useLockRemaining) ||
                (state.maximum == state.count && state.remaining != 0)) return null;
            return new SkillRecharge { Count = state.count, Maximum = state.maximum,
                ReadyAt = state.maximum == state.count ? 0 : now + state.remaining,
                useReadyAt = CheckpointNumber.Deadline(state.useLockRemaining, now) };
        }

        internal void Update(double now, int max, double interval, int? initialCharges = null)
        {
            if (Maximum == 0) Count = initialCharges ?? max;
            Maximum = max;
            Count = Math.Min(Count, Maximum);
            if (Count >= Maximum) { ReadyAt = 0; return; }
            if (ReadyAt == 0) ReadyAt = now + interval;
            while (Count < Maximum && now >= ReadyAt)
            {
                Count++;
                ReadyAt = Count < Maximum ? ReadyAt + interval : 0;
            }
        }

        internal void AdvanceExtra(double now, double seconds)
        {
            if (Count < Maximum && ReadyAt != 0) ReadyAt = Math.Max(now, ReadyAt - seconds);
        }

        internal void ScaleRemaining(double now, double multiplier)
        {
            if (ReadyAt > now && Count < Maximum) ReadyAt = now + (ReadyAt - now) * multiplier;
        }

        internal void Spend(double now, double interval, double useLock = 0)
        {
            Count--;
            useReadyAt = CheckpointNumber.Deadline(useLock, now);
            if (ReadyAt == 0) ReadyAt = now + interval;
        }
    }

    internal sealed class SkillTiming
    {
        private readonly SkillDelivery delivery;
        private readonly SkillRankData rank;
        private readonly Vector3 origin, destination;
        private readonly double started;
        private readonly double end;
        private double next;
        internal bool Complete { get; private set; }
        internal bool HasMoved(Vector3 position) => position != origin;
        internal Vector3 VisualPosition(double now) => delivery == SkillDelivery.VisualTravel
            ? Vector3.MoveTowards(origin, destination, (float)Math.Max(0, now - started) * rank.VisualSpeed) : destination;

        internal SkillTiming(SkillDelivery delivery, SkillRankData rank, double now, Vector3 origin, Vector3 destination)
        {
            this.delivery = delivery;
            this.rank = rank;
            this.origin = origin;
            this.destination = destination;
            started = now;
            end = now + rank.Duration;
            next = delivery switch
            {
                SkillDelivery.VisualTravel => now + Vector3.Distance(origin, destination) / rank.VisualSpeed,
                SkillDelivery.Delayed => now + rank.Delay,
                SkillDelivery.Sustained => now + rank.Tick,
                _ => now
            };
        }

        internal static SkillTiming Restore(SkillDelivery delivery, SkillRankData rank, PendingSquadAction saved, double now) =>
            new SkillTiming(delivery, rank, saved, now);

        private SkillTiming(SkillDelivery delivery, SkillRankData rank, PendingSquadAction saved, double now)
        {
            this.delivery = delivery;
            this.rank = rank;
            origin = saved.effectOrigin;
            destination = saved.effectDestination;
            started = now - saved.effectAge;
            end = now + saved.effectEnd;
            next = now + saved.nextTick;
        }

        internal void Advance(double now, Action effect)
        {
            if (Complete) return;
            if (delivery != SkillDelivery.Sustained)
            {
                if (now < next) return;
                Complete = true;
                effect();
                return;
            }

            const double tolerance = 1e-9;
            while (!Complete && next <= now + tolerance && next <= end + tolerance)
            {
                next += rank.Tick;
                effect();
            }
            if (now >= end) Complete = true;
        }

        internal void Capture(PendingSquadAction action, double now)
        {
            action.effectOrigin = origin;
            action.effectDestination = destination;
            action.effectAge = CheckpointNumber.Remaining(now, started);
            action.nextTick = CheckpointNumber.Remaining(next, now);
            action.effectEnd = CheckpointNumber.Remaining(end, now);
        }

        internal void Cancel() => Complete = true;
    }
}
