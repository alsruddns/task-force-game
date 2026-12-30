using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class DevelopmentExerciseHealth
    {
        internal static double AfterLoss(double health, double amount) =>
            health - CombatDamage.Route(DamageKind.DirectHealth, amount, 0, health).HealthLoss;
    }

    internal sealed class DevelopmentBioExercises
    {
        private readonly List<DevelopmentBioMarker> markers = new();
        private readonly List<Guid> selected = new();
        internal IReadOnlyList<DevelopmentBioMarker> Markers => markers;
        internal int SelectedCount => selected.Count;

        internal bool Register(Vector3 point, int grade)
        {
            if (!CheckpointNumber.Vector(point) || grade is < 1 or > 4) return false;
            markers.Add(new DevelopmentBioMarker(Guid.NewGuid(), point, grade, DevelopmentVitals.BioExerciseHealth));
            return true;
        }

        internal bool IsSelected(Guid id) => selected.Contains(id);

        internal bool Select(Guid id, bool enabled)
        {
            if (!markers.Any(marker => marker.Id == id)) return false;
            if (enabled)
            {
                if (!selected.Contains(id)) selected.Add(id);
            }
            else selected.Remove(id);
            return true;
        }

        internal DevelopmentBioMarker[] Eligible(Vector3 origin, SkillRankData data) =>
            InArea(origin, data.Range).OrderByDescending(marker => marker.Grade).Take(data.AreaEventCount).ToArray();

        internal IEnumerable<DevelopmentBioMarker> InArea(Vector3 origin, float radius) =>
            selected.Select(id => markers.Find(marker => marker.Id == id))
                .Where(marker => marker != null && marker.Health > 0 &&
                    (marker.Point - origin).sqrMagnitude <= radius * radius);

        internal void Advance(double seconds)
        {
            foreach (var marker in markers) marker.Advance(seconds);
        }

        internal DevelopmentBioExerciseCheckpoint Capture() => new()
        {
            Markers = markers.Select(marker => marker.Copy()).ToArray(),
            Selected = selected.ToArray()
        };

        internal static DevelopmentBioExercises Restore(DevelopmentBioExerciseCheckpoint saved,
            HashSet<Guid> allIds, Func<Vector3, bool> validPoint)
        {
            if (saved?.Markers == null || saved.Selected == null ||
                saved.Selected.Distinct().Count() != saved.Selected.Length) return null;
            var exercise = new DevelopmentBioExercises();
            foreach (var marker in saved.Markers)
            {
                if (marker == null || marker.Id == Guid.Empty || !allIds.Add(marker.Id) ||
                    marker.Grade is < 1 or > 4 || !validPoint(marker.Point) ||
                    !CheckpointNumber.Time(marker.Health) || marker.Health > DevelopmentVitals.BioExerciseHealth ||
                    !marker.ValidStatus()) return null;
                exercise.markers.Add(marker.Copy());
            }
            foreach (var id in saved.Selected)
                if (!exercise.Select(id, true)) return null;
            return exercise;
        }
    }

    internal sealed class DevelopmentBioMarker
    {
        internal Guid Id { get; }
        internal Vector3 Point { get; }
        internal int Grade { get; }
        internal double Health { get; private set; }
        internal double ActionLockRemaining { get; private set; }
        internal int StormTicksLeft { get; private set; }
        private double nextStormTick;
        private int stormHealthLoss;
        internal double StormRemaining => StormTicksLeft > 0 ? nextStormTick + StormTicksLeft - 1 : 0;

        internal DevelopmentBioMarker(Guid id, Vector3 point, int grade, double health)
        {
            Id = id;
            Point = point;
            Grade = grade;
            Health = health;
        }

        internal void Apply(double amount)
        {
            Health = DevelopmentExerciseHealth.AfterLoss(Health, amount);
            if (Health <= 0)
            {
                ActionLockRemaining = 0;
                StormTicksLeft = 0;
                nextStormTick = 0;
                stormHealthLoss = 0;
            }
        }

        internal void ApplyPhase(SkillRankData data)
        {
            Apply(data.AreaHealthLoss);
            if (Health > 0) ActionLockRemaining = data.Duration;
        }

        internal void ApplyStorm(SkillRankData data)
        {
            StormTicksLeft = (int)(data.Duration / data.Tick);
            nextStormTick = data.Tick;
            stormHealthLoss = data.AreaHealthLoss;
        }

        internal void Advance(double seconds)
        {
            ActionLockRemaining = Math.Max(0, ActionLockRemaining - seconds);
            if (StormTicksLeft == 0) return;
            nextStormTick -= seconds;
            while (StormTicksLeft > 0 && nextStormTick <= 0)
            {
                StormTicksLeft--;
                nextStormTick++;
                Apply(stormHealthLoss);
            }
            if (StormTicksLeft == 0)
            {
                nextStormTick = 0;
                stormHealthLoss = 0;
            }
        }

        internal bool ValidStatus() =>
            CheckpointNumber.Time(ActionLockRemaining) && ActionLockRemaining <= 2 &&
            (Health > 0 || (ActionLockRemaining == 0 && StormTicksLeft == 0)) &&
            (StormTicksLeft == 0 ? nextStormTick == 0 && stormHealthLoss == 0 :
                StormTicksLeft is >= 1 and <= 3 && CheckpointNumber.Time(nextStormTick) && nextStormTick > 0 &&
                nextStormTick <= 1 && stormHealthLoss is 2000 or 2500 or 3000 or 3500);

        internal DevelopmentBioMarker Copy() => new(Id, Point, Grade, Health)
        {
            ActionLockRemaining = ActionLockRemaining, StormTicksLeft = StormTicksLeft,
            nextStormTick = nextStormTick, stormHealthLoss = stormHealthLoss
        };
    }

    internal sealed class DevelopmentBioExerciseCheckpoint
    {
        internal DevelopmentBioMarker[] Markers;
        internal Guid[] Selected;
    }
}
