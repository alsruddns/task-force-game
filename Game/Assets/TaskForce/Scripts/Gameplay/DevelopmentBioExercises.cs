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

        internal DevelopmentBioMarker[] Eligible(Vector3 origin, SkillRankData data)
        {
            // Equal grades retain the user's selection order in this QA exercise.
            return selected.Select(id => markers.Find(marker => marker.Id == id))
                .Where(marker => marker != null && marker.Health > 0 &&
                    (marker.Point - origin).sqrMagnitude <= data.Range * data.Range)
                .OrderByDescending(marker => marker.Grade).Take(data.AreaEventCount).ToArray();
        }

        internal DevelopmentBioExerciseCheckpoint Capture() => new()
        {
            Markers = markers.Select(marker => new DevelopmentBioMarker(marker.Id, marker.Point, marker.Grade, marker.Health)).ToArray(),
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
                    !CheckpointNumber.Time(marker.Health) || marker.Health > DevelopmentVitals.BioExerciseHealth) return null;
                exercise.markers.Add(new DevelopmentBioMarker(marker.Id, marker.Point, marker.Grade, marker.Health));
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

        internal DevelopmentBioMarker(Guid id, Vector3 point, int grade, double health)
        {
            Id = id;
            Point = point;
            Grade = grade;
            Health = health;
        }

        internal void Apply(double amount) => Health = DevelopmentExerciseHealth.AfterLoss(Health, amount);
    }

    internal sealed class DevelopmentBioExerciseCheckpoint
    {
        internal DevelopmentBioMarker[] Markers;
        internal Guid[] Selected;
    }
}
