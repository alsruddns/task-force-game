using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct TimedCreatureAreaTuning
    {
        public float radius, slowFraction;
        public int initialLoss, tickLoss, sequenceCount;
        public double duration, interval;
        public bool explosive;
        public double explosiveBonus;
        public CreatureGradeHpTuning gradeBonus;

        internal TimedCreatureAreaTuning(SkillRankData rank)
        {
            radius = rank.AreaRadius;
            slowFraction = rank.SlowFraction;
            initialLoss = rank.DirectHealthLoss;
            tickLoss = rank.AreaHealthLoss;
            sequenceCount = rank.AreaEventCount;
            duration = rank.Duration;
            interval = rank.Tick;
            explosive = false;
            explosiveBonus = 0;
            gradeBonus = default;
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

        internal bool IsMovementArea => slowFraction > 0;

        internal bool ValidFor(string skillId)
        {
            if (!float.IsFinite(radius) || radius <= 0 || !gradeBonus.Valid ||
                (gradeBonus.fraction > 0 && !ClassSkills.UsesGiantSlayer(skillId)) ||
                (explosive ? skillId != ClassSkills.MortarFieldId || !CheckpointNumber.Time(explosiveBonus) : explosiveBonus != 0))
                return false;
            if (skillId is ClassSkills.GrenadierSlowAreaId or EquipmentContent.SmokeGrenadeId)
                return slowFraction is > 0 and <= 1 && double.IsFinite(duration) && duration > 0 &&
                    interval == 0 && initialLoss == 0 && tickLoss == 0;
            if (ClassSkills.IsIndependentAreaSequence(skillId))
                return sequenceCount >= (skillId == ClassSkills.RadioAreaSequenceId ? 1 : 2) &&
                    slowFraction == 0 && initialLoss == 0 && tickLoss > 0 &&
                    TickCount == 1 && double.IsFinite(interval * sequenceCount);
            return sequenceCount == 0 && slowFraction == 0 && (skillId == ClassSkills.InfiltrationFieldId ? initialLoss > 0 : initialLoss == 0) &&
                tickLoss > 0 && TickCount > 0;
        }
    }

    [Serializable]
    internal sealed class TimedCreatureAreaCheckpoint
    {
        public string id, owner, skill;
        internal string SkillId => string.IsNullOrEmpty(skill) ? ClassSkills.InfiltrationFieldId : skill;
        internal bool InventorySmoke => SkillId == EquipmentContent.SmokeGrenadeId;
        public Vector3 position;
        public int floor, ticksLeft;
        public double nextTick;
        public TimedCreatureAreaTuning tuning;

        private double MaxNextTick => ClassSkills.IsIndependentAreaSequence(SkillId) ? tuning.interval * tuning.sequenceCount : tuning.interval;
        internal double Remaining => nextTick + (ticksLeft - 1) * tuning.interval;
        internal bool Valid => !string.IsNullOrEmpty(owner) && floor > 0 && CheckpointNumber.Vector(position) &&
            (InventorySmoke || ClassSkills.TimedCreatureAreaRole(SkillId) != null) && tuning.ValidFor(SkillId) &&
            CheckpointNumber.Time(nextTick) && (tuning.IsMovementArea
                ? ticksLeft == 1 && nextTick > 0 && nextTick <= tuning.duration + .000001
                : ticksLeft >= 1 && ticksLeft <= tuning.TickCount && nextTick <= MaxNextTick + .000001);
    }

    internal sealed class TimedCreatureArea
    {

        internal Combatant Owner { get; }
        internal Vector3 Position { get; }
        internal int Floor { get; }
        internal double EndsAt { get; }
        internal bool Complete => ticksLeft == 0;
        internal bool IsMovementArea => tuning.IsMovementArea;
        internal bool InventorySmoke => skillId == EquipmentContent.SmokeGrenadeId;
        internal float Radius => tuning.radius;
        internal bool IndependentPulse => ClassSkills.IsIndependentAreaSequence(skillId);
        internal float SlowFraction => tuning.slowFraction;

        private readonly string id, skillId;
        private readonly TimedCreatureAreaTuning tuning;
        private int ticksLeft;
        private double nextTick;

        internal TimedCreatureArea(TimedCreatureAreaCheckpoint saved, Combatant owner, double now)
        {
            id = saved.id;
            skillId = saved.SkillId;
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

        internal void ApplyInitial()
        {
            if (tuning.initialLoss > 0)
                Owner.ApplyMonsterAreaHealthStatus(Position, Floor, tuning.radius, tuning.initialLoss, ClassSkills.EnergyAreaStatus,
                    resultEffectId: ClassSkills.UsesGiantSlayer(skillId) ? skillId : null, gradeBonus: tuning.gradeBonus);
        }

        internal void Advance(double now, Func<Vector3, double, bool> blocked)
        {
            if (IsMovementArea)
            {
                if (now >= EndsAt) ticksLeft = 0;
                return;
            }
            while (ticksLeft > 0 && nextTick <= now)
            {
                double tickAt = nextTick;
                ticksLeft--;
                nextTick += tuning.interval;
                var classification = skillId == ClassSkills.RadioAreaSequenceId ? ClassSkills.RadioAreaSequence.DamageClassification :
                    tuning.explosive ? ClassSkills.MortarAreaStatus : ClassSkills.EnergyAreaStatus;
                Owner.ApplyMonsterAreaHealthStatus(Position, Floor, tuning.radius, tuning.tickLoss, classification,
                    blocked: IndependentPulse ? null : point => blocked(point, tickAt),
                    resultEffectId: ClassSkills.UsesGiantSlayer(skillId) ? skillId : null,
                    gradeBonus: tuning.gradeBonus, typedBonus: tuning.explosiveBonus, periodic: !IndependentPulse,
                    readout: IndependentPulse ? (skillId, classification) : null);
            }
        }

        internal TimedCreatureAreaCheckpoint Capture(double now) => new()
        {
            id = id, owner = Owner.InstallationOwner.UnitId, skill = skillId, position = Position, floor = Floor,
            tuning = tuning, ticksLeft = ticksLeft, nextTick = CheckpointNumber.Remaining(nextTick, now)
        };
    }

    public sealed partial class Encounter
    {
        private readonly List<TimedCreatureArea> timedCreatureAreas = new();

        internal bool CanPlaceTimedCreatureArea(Combatant owner, Vector3 point, int floor, float radius, double now)
        {
            foreach (var field in timedCreatureAreas)
            {
                if (field.IsMovementArea || field.IndependentPulse || field.Floor != floor || field.EndsAt <= now) continue;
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

        internal bool PlaceTimedCreatureArea(string skillId, Combatant owner, Vector3 point, int floor, SkillRankData rank, double now)
        {
            var tuning = new TimedCreatureAreaTuning(rank);
            if (ClassSkills.UsesGiantSlayer(skillId)) tuning.gradeBonus = owner.GiantSlayerTuning();
            if (skillId == ClassSkills.MortarFieldId)
            {
                tuning.explosive = true;
                tuning.explosiveBonus = owner.TypedSkillHpBonus(ClassSkills.MortarAreaStatus);
            }
            if (!tuning.ValidFor(skillId) ||
                (!tuning.IsMovementArea && !CanPlaceTimedCreatureArea(owner, point, floor, rank.AreaRadius, now))) return false;
            var field = new TimedCreatureArea(new TimedCreatureAreaCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = owner.InstallationOwner.UnitId, skill = skillId, position = point, floor = floor,
                tuning = tuning, ticksLeft = tuning.IsMovementArea ? 1 : tuning.TickCount,
                nextTick = tuning.IsMovementArea ? tuning.duration : tuning.interval
            }, owner, now);
            timedCreatureAreas.Add(field);
            field.ApplyInitial();
            return true;
        }

        internal bool CanPlaceInventorySmoke(Combatant owner, Vector3 point, ItemDefinition item, out int floor)
        {
            floor = 0;
            return item?.Id == EquipmentContent.SmokeGrenadeId && owner?.CanUseSkill == true &&
                owner.InstallationOwner != null && supportMap != null && CheckpointNumber.Vector(point) &&
                supportMap.Bounds.Contains(MapRoute.Flat(point)) &&
                (MapRoute.Flat(point) - MapRoute.Flat(owner.transform.position)).sqrMagnitude <= item.PointRange * item.PointRange &&
                supportFloors?.TryResolveAreaFloor(point, out floor) == true;
        }

        internal bool PlaceInventorySmoke(Combatant owner, Vector3 point, ItemDefinition item, double now)
        {
            if (!CanPlaceInventorySmoke(owner, point, item, out int floor)) return false;
            var tuning = new TimedCreatureAreaTuning
            {
                radius = item.Magnitude, duration = item.Duration, slowFraction = item.AreaMovementSlow
            };
            if (!tuning.ValidFor(item.Id)) return false;
            timedCreatureAreas.Add(new TimedCreatureArea(new TimedCreatureAreaCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), owner = owner.InstallationOwner.UnitId, skill = item.Id,
                position = point, floor = floor, tuning = tuning, ticksLeft = 1, nextTick = tuning.duration
            }, owner, now));
            return true;
        }

        private void DrawInventorySmokeAreas(double now)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.75f, .79f, .83f, .75f);
            foreach (var area in timedCreatureAreas)
            {
                if (!area.InventorySmoke || now >= area.EndsAt || !CanExploreMapPoint(area.Position) ||
                    !supportFloors.IsExplorationFloorDisplayed(area.Position, area.Floor)) continue;
                RtsInputController.DrawRangeRing(view, area.Position, area.Radius, dashed: true);
                var point = view.WorldToScreenPoint(area.Position);
                if (point.z > 0)
                    UiText.DrawMarker(new Rect(point.x - 36, Screen.height - point.y - 20, 144, 22),
                        "InventorySmokeMarker", Math.Ceiling(area.EndsAt - now));
            }
            GUI.color = previous;
        }

        internal bool TryPlanIndependentAreaSequence(Vector3 origin, Vector3 anchor, SkillRankData rank,
            out Vector3[] centers, out int floor)
        {
            centers = null;
            floor = 0;
            var direction = MapRoute.Flat(anchor - origin);
            if (rank.AreaEventCount < 1 ||
                supportFloors?.TryResolveAreaFloor(anchor, out floor) != true ||
                (rank.AreaEventCount > 1 && direction.sqrMagnitude <= .000001f)) return false;

            direction.Normalize();
            var step = new Vector3(direction.x, 0, direction.y) * rank.AreaSpacing;
            var points = new Vector3[rank.AreaEventCount];
            points[0] = anchor;
            for (int i = 1; i < points.Length; i++)
            {
                var point = supportFloors.DisplayedExplorationPoint(anchor + step * i);
                if (!supportFloors.TryResolveAreaFloor(point, out int nextFloor) || nextFloor != floor) return false;
                points[i] = point;
            }
            centers = points;
            return true;
        }

        internal bool QueueIndependentAreaSequence(string skillId, Combatant owner, Vector3[] centers, int floor,
            SkillRankData rank, double now)
        {
            bool immediateFirstPulse = skillId == ClassSkills.RadioAreaSequenceId;
            var tuning = new TimedCreatureAreaTuning(rank);
            if (centers.Length != tuning.sequenceCount || !tuning.ValidFor(skillId)) return false;
            for (int i = 0; i < centers.Length; i++)
            {
                var pulse = new TimedCreatureAreaCheckpoint
                {
                    id = Guid.NewGuid().ToString("N"), owner = owner.InstallationOwner.UnitId, skill = skillId,
                    position = centers[i], floor = floor, tuning = tuning, ticksLeft = 1,
                    nextTick = tuning.interval * (immediateFirstPulse ? i : i + 1)
                };
                var field = new TimedCreatureArea(pulse, owner, now);
                if (pulse.nextTick == 0) field.Advance(now, null);
                else timedCreatureAreas.Add(field);
            }
            return true;
        }

        internal void AdvanceTimedCreatureAreas(double now)
        {
            for (int i = 0; i < timedCreatureAreas.Count; i++)
            {
                var field = timedCreatureAreas[i];
                field.Advance(now, (point, tickAt) =>
                {
                    // As creatures move, an earlier active field keeps precedence over overlap.
                    for (int earlier = 0; earlier < i; earlier++)
                    {
                        var active = timedCreatureAreas[earlier];
                        if (!active.IsMovementArea && !active.IndependentPulse && active.Floor == field.Floor && active.EndsAt >= tickAt && active.Covers(point))
                            return true;
                    }
                    return false;
                });
            }
            timedCreatureAreas.RemoveAll(field => field.Complete);
        }

        internal float InventoryLightSlowAt(Vector3 point, double now) =>
            squadVision?.Flares.MovementSlowAt(point, now) ?? 0;

        internal float CreatureAreaSlowAt(Vector3 point, double now)
        {
            float strongest = InventoryLightSlowAt(point, now);
            int? floor = null;
            foreach (var field in timedCreatureAreas)
            {
                if (field.SlowFraction <= strongest || now >= field.EndsAt || !field.Covers(point)) continue;
                floor ??= supportFloors.FloorAt(point);
                if (field.Floor == floor) strongest = field.SlowFraction;
            }
            return strongest;
        }

        private TimedCreatureAreaCheckpoint[] CaptureTimedCreatureAreas(double now) => timedCreatureAreas.Count == 0
            ? null : timedCreatureAreas.Select(field => field.Capture(now)).ToArray();

        private void RestoreTimedCreatureAreas(TimedCreatureAreaCheckpoint[] saved,
            IReadOnlyDictionary<string, Combatant> allies, double now)
        {
            timedCreatureAreas.Clear();
            if (saved == null) return;
            foreach (var row in saved)
                timedCreatureAreas.Add(new TimedCreatureArea(row, allies[row.owner], now));
        }
    }
}
