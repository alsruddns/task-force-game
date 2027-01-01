using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct InfiltrationFieldTuning
    {
        public float radius;
        public int initialLoss, tickLoss;
        public double duration, interval;

        internal InfiltrationFieldTuning(SkillRankData rank)
        {
            radius = rank.AreaRadius;
            initialLoss = rank.DirectHealthLoss;
            tickLoss = rank.AreaHealthLoss;
            duration = rank.Duration;
            interval = rank.Tick;
        }

        internal int TickCount
        {
            get
            {
                if (!double.IsFinite(duration) || !double.IsFinite(interval) || duration <= 0 || interval <= 0)
                    return 0;
                double count = duration / interval;
                double rounded = Math.Round(count);
                return rounded >= 1 && rounded <= int.MaxValue && Math.Abs(count - rounded) <= .00001
                    ? (int)rounded : 0;
            }
        }

        internal bool Valid => float.IsFinite(radius) && radius > 0 && initialLoss > 0 && tickLoss > 0 && TickCount > 0;
    }

    [Serializable]
    internal sealed class InfiltrationFieldCheckpoint
    {
        public string id, owner;
        public Vector3 position;
        public int floor, ticksLeft;
        public double nextTick;
        public InfiltrationFieldTuning tuning;

        internal double Remaining => nextTick + (ticksLeft - 1) * tuning.interval;
        internal bool Valid => !string.IsNullOrEmpty(owner) && floor > 0 && CheckpointNumber.Vector(position) &&
            tuning.Valid && ticksLeft >= 1 && ticksLeft <= tuning.TickCount &&
            CheckpointNumber.Time(nextTick) && nextTick <= tuning.interval + .000001;
    }

    internal sealed class InfiltrationEnergyField
    {
        private static readonly GameDamageClassification EnergyStatus =
            new(GameDamageType.Energy, GameDamageSource.Skill, shape: GameDamageShape.Area);

        internal Combatant Owner { get; }
        internal Vector3 Position { get; }
        internal int Floor { get; }
        internal double EndsAt { get; }
        internal bool Complete => ticksLeft == 0;

        private readonly string id;
        private readonly InfiltrationFieldTuning tuning;
        private int ticksLeft;
        private double nextTick;

        internal InfiltrationEnergyField(InfiltrationFieldCheckpoint saved, Combatant owner, double now)
        {
            id = saved.id;
            Owner = owner;
            Position = saved.position;
            Floor = saved.floor;
            tuning = saved.tuning;
            ticksLeft = saved.ticksLeft;
            nextTick = now + saved.nextTick;
            EndsAt = now + saved.Remaining;
        }

        internal bool Covers(Vector3 point) =>
            (MapRoute.Flat(point) - MapRoute.Flat(Position)).sqrMagnitude <= tuning.radius * tuning.radius;

        internal void ApplyInitial() => Owner.ApplyMonsterAreaHealthStatus(Position, Floor, tuning.radius,
            tuning.initialLoss, EnergyStatus);

        internal void Advance(double now, Func<Vector3, double, bool> blocked)
        {
            while (ticksLeft > 0 && nextTick <= now)
            {
                double tickAt = nextTick;
                ticksLeft--;
                nextTick += tuning.interval;
                Owner.ApplyMonsterAreaHealthStatus(Position, Floor, tuning.radius, tuning.tickLoss,
                    EnergyStatus, blocked: point => blocked(point, tickAt));
            }
        }

        internal InfiltrationFieldCheckpoint Capture(double now) => new()
        {
            id = id, owner = Owner.InstallationOwner.UnitId, position = Position, floor = Floor,
            tuning = tuning, ticksLeft = ticksLeft, nextTick = CheckpointNumber.Remaining(nextTick, now)
        };
    }

    public sealed partial class Encounter
    {
        private readonly List<InfiltrationEnergyField> infiltrationFields = new();

        internal bool CanPlaceInfiltrationField(Combatant owner, Vector3 point, int floor, float radius, double now)
        {
            foreach (var field in infiltrationFields)
            {
                if (field.Floor != floor || field.EndsAt <= now) continue;
                foreach (var creature in Actors)
                {
                    if (!owner.IsValidMonsterStatusTarget(creature)) continue;
                    Vector3 position = creature.transform.position;
                    if ((MapRoute.Flat(position) - MapRoute.Flat(point)).sqrMagnitude <= radius * radius &&
                        field.Covers(position) && supportFloors.FloorAt(position) == floor) return false;
                }
            }
            return true;
        }

        internal bool PlaceInfiltrationField(Combatant owner, Vector3 point, int floor, SkillRankData rank, double now)
        {
            if (!CanPlaceInfiltrationField(owner, point, floor, rank.AreaRadius, now)) return false;
            var tuning = new InfiltrationFieldTuning(rank);
            var field = new InfiltrationEnergyField(new InfiltrationFieldCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = owner.InstallationOwner.UnitId, position = point, floor = floor,
                tuning = tuning, ticksLeft = tuning.TickCount, nextTick = tuning.interval
            }, owner, now);
            infiltrationFields.Add(field);
            field.ApplyInitial();
            return true;
        }

        internal void AdvanceInfiltrationFields(double now)
        {
            for (int i = 0; i < infiltrationFields.Count; i++)
            {
                var field = infiltrationFields[i];
                field.Advance(now, (point, tickAt) =>
                {
                    // As creatures move, an earlier active field keeps precedence over overlap.
                    for (int earlier = 0; earlier < i; earlier++)
                    {
                        var active = infiltrationFields[earlier];
                        if (active.Floor == field.Floor && active.EndsAt >= tickAt && active.Covers(point)) return true;
                    }
                    return false;
                });
            }
            infiltrationFields.RemoveAll(field => field.Complete);
        }

        private InfiltrationFieldCheckpoint[] CaptureInfiltrationFields(double now) => infiltrationFields.Count == 0
            ? null : infiltrationFields.Select(field => field.Capture(now)).ToArray();

        private void RestoreInfiltrationFields(InfiltrationFieldCheckpoint[] saved,
            IReadOnlyDictionary<string, Combatant> allies, double now)
        {
            infiltrationFields.Clear();
            if (saved == null) return;
            foreach (var row in saved)
                infiltrationFields.Add(new InfiltrationEnergyField(row, allies[row.owner], now));
        }
    }
}
