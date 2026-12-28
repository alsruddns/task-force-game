using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class SkillRecharge
    {
        internal int Count { get; private set; }
        internal int Maximum { get; private set; }
        internal double ReadyAt { get; private set; }

        internal void Update(double now, int max, double interval)
        {
            if (Maximum == 0) Count = max;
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

        internal void ScaleRemaining(double now, double multiplier)
        {
            if (ReadyAt > now && Count < Maximum) ReadyAt = now + (ReadyAt - now) * multiplier;
        }

        internal void Spend(double now, double interval)
        {
            Count--;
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

        internal void Cancel() => Complete = true;
    }
}
