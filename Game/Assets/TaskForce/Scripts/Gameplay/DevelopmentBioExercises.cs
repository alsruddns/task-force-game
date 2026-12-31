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
        internal const int PyroFanAngle = 60;
        private readonly List<DevelopmentBioMarker> markers = new();
        private readonly List<Guid> selected = new();
        internal IReadOnlyList<DevelopmentBioMarker> Markers => markers;
        internal int SelectedCount => selected.Count;

        internal bool Register(Vector3 point, int grade, bool sustained = false, bool signalPractice = false, string manaProfile = null)
        {
            if (!CheckpointNumber.Vector(point) || grade is < 1 or > 4 ||
                (!string.IsNullOrEmpty(manaProfile) && (signalPractice || !DevelopmentBioMarker.IsManaPracticeProfile(manaProfile)))) return false;
            markers.Add(new DevelopmentBioMarker(Guid.NewGuid(), point, grade, sustained, signalPractice, manaProfile));
            return true;
        }

        internal DevelopmentBioMarker SingleSelectedMarker => selected.Count == 1
            ? FindLivingMarker(selected[0]) : null;

        internal DevelopmentBioMarker FindLivingMarker(Guid id) => markers.Find(marker => marker.Id == id && marker.Health > 0);

        internal bool IsSelected(Guid id) => selected.Contains(id);

        internal bool Select(Guid id, bool enabled)
        {
            if (!markers.Any(marker => marker.Id == id && !marker.DisplayPracticeOnly)) return false;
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

        internal IEnumerable<DevelopmentBioMarker> InFan(Vector3 origin, Vector3 forward, float radius)
        {
            Vector2 direction = MapRoute.Flat(forward).normalized;
            float minimumDot = Mathf.Cos(PyroFanAngle * .5f * Mathf.Deg2Rad);
            var flatOrigin = MapRoute.Flat(origin);
            return selected.Select(id => markers.Find(marker => marker.Id == id)).Where(marker =>
            {
                if (marker == null || marker.Health <= 0) return false;
                Vector2 offset = MapRoute.Flat(marker.Point) - flatOrigin;
                return offset.sqrMagnitude <= radius * radius &&
                    Vector2.Dot(direction, offset) >= minimumDot * offset.magnitude;
            });
        }

        internal void Advance(double seconds)
        {
            foreach (var marker in markers) marker.Advance(seconds);
        }

        internal DevelopmentBioExerciseCheckpoint Capture() => new()
        {
            Markers = markers.Select(marker => marker.Capture()).ToArray(),
            Selected = selected.ToArray()
        };

        internal static DevelopmentBioExercises Restore(DevelopmentBioExerciseCheckpoint saved,
            HashSet<Guid> allIds, Func<Vector3, bool> validPoint, bool expandedRoster = false)
        {
            if (saved?.Markers == null || saved.Selected == null ||
                saved.Selected.Distinct().Count() != saved.Selected.Length) return null;
            var exercise = new DevelopmentBioExercises();
            foreach (var row in saved.Markers)
            {
                if (row == null || row.Id == Guid.Empty || !allIds.Add(row.Id) ||
                    row.Grade is < 1 or > 4 || !validPoint(row.Point) || ((row.SignalPractice || !string.IsNullOrEmpty(row.ManaProfile)) && !expandedRoster)) return null;
                var marker = DevelopmentBioMarker.Restore(row);
                if (marker == null) return null;
                exercise.markers.Add(marker);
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
        internal bool SignalPractice { get; }
        internal string ManaProfile { get; }
        internal bool DisplayPracticeOnly => SignalPractice || ManaProfile != null;
        internal double Mana => mana.Current;
        internal int MaximumMana => mana.Profile.Maximum;
        private MonsterMana mana;

        internal static bool IsManaPracticeProfile(string profile) => profile is
            Map01MonsterDesignCatalog.HunterId or Map01MonsterDesignCatalog.TitanId or Map01MonsterDesignCatalog.CreeperId;

        internal bool TryReducePracticeMana(double amount) => ManaProfile != null && mana.TryReduce(amount);
        private readonly bool sustained;
        private DevelopmentBurnTicker burn;
        internal double MaximumHealth => sustained ? DevelopmentSupportState.SustainedExerciseHealth : DevelopmentVitals.BioExerciseHealth;
        internal double Health { get; private set; }
        internal (int Stacks, int PerSecond, double Remaining) BurnStatus => burn?.Status ?? default;
        internal double ActionLockRemaining { get; private set; }
        internal int StormTicksLeft { get; private set; }
        private double nextStormTick;
        private int stormHealthLoss;
        internal double StormRemaining => StormTicksLeft > 0 ? nextStormTick + StormTicksLeft - 1 : 0;

        internal DevelopmentBioMarker(Guid id, Vector3 point, int grade, bool sustained, bool signalPractice = false, string manaProfile = null)
        {
            ManaProfile = string.IsNullOrEmpty(manaProfile) ? null : manaProfile;
            mana = new MonsterMana(MonsterManaProfile.For(ManaProfile));
            SignalPractice = signalPractice;
            Id = id;
            Point = point;
            Grade = grade;
            this.sustained = sustained;
            Health = MaximumHealth;
        }

        internal void Apply(double amount)
        {
            Health = DevelopmentExerciseHealth.AfterLoss(Health, amount);
            ClearEffectsIfDepleted();
        }

        private void ClearEffectsIfDepleted()
        {
            if (Health <= 0)
            {
                burn = null;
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

        internal void ApplyPyro(DevelopmentRosterMember source, SkillRankData data)
        {
            Apply(data.AreaHealthLoss);
            if (Health > 0)
            {
                burn ??= new DevelopmentBurnTicker();
                burn.Attach(source, DevelopmentBurn.MaximumStacks);
            }
        }

        internal void ApplyStorm(SkillRankData data)
        {
            if (data.DirectHealthLoss > 0) Apply(data.DirectHealthLoss);
            if (Health <= 0) return;
            StormTicksLeft = (int)(data.Duration / data.Tick);
            nextStormTick = data.Tick;
            stormHealthLoss = data.AreaHealthLoss;
        }

        internal void Advance(double seconds)
        {
            mana.Recover(seconds);
            ActionLockRemaining = Math.Max(0, ActionLockRemaining - seconds);
            if (burn != null)
            {
                Health = burn.Advance(seconds, Health);
                ClearEffectsIfDepleted();
                if (BurnStatus.Stacks == 0) burn = null;
            }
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
                StormTicksLeft is >= 1 and <= 5 && CheckpointNumber.Time(nextStormTick) && nextStormTick > 0 &&
                nextStormTick <= 1 && stormHealthLoss is 1000 or 1500 or 2000 or 2500 or 3000 or 3500);

        internal DevelopmentBioMarkerCheckpoint Capture()
        {
            double tick = 0;
            var status = burn?.Capture(out tick);
            return new DevelopmentBioMarkerCheckpoint
            {
                Id = Id, Point = Point, Grade = Grade, Sustained = sustained, SignalPractice = SignalPractice, Health = Health, Burn = status, BurnTick = tick,
                ActionLockRemaining = ActionLockRemaining, StormTicksLeft = StormTicksLeft,
                StormTick = nextStormTick, StormHealthLoss = stormHealthLoss,
                ManaProfile = ManaProfile, Mana = Mana
            };
        }

        internal static DevelopmentBioMarker Restore(DevelopmentBioMarkerCheckpoint row)
        {
            if (!string.IsNullOrEmpty(row.ManaProfile) && (row.SignalPractice || !IsManaPracticeProfile(row.ManaProfile))) return null;
            var marker = new DevelopmentBioMarker(row.Id, row.Point, row.Grade, row.Sustained, row.SignalPractice, row.ManaProfile)
            {
                Health = row.Health, ActionLockRemaining = row.ActionLockRemaining, StormTicksLeft = row.StormTicksLeft,
                nextStormTick = row.StormTick, stormHealthLoss = row.StormHealthLoss
            };
            if (!marker.mana.Restore(marker.ManaProfile != null, row.Mana) ||
                !CheckpointNumber.Time(marker.Health) || marker.Health > marker.MaximumHealth || !marker.ValidStatus())
                return null;
            if (row.Burn == null) return row.BurnTick == 0 ? marker : null;
            marker.burn = DevelopmentBurnTicker.Restore(row.Burn, row.BurnTick, row.Health);
            return marker.burn == null ? null : marker;
        }
    }

    [Serializable]
    internal sealed class DevelopmentBioMarkerCheckpoint
    {
        internal Guid Id;
        internal Vector3 Point;
        internal int Grade, StormTicksLeft, StormHealthLoss;
        internal bool Sustained;
        [System.Runtime.Serialization.OptionalField] internal bool SignalPractice;
        [System.Runtime.Serialization.OptionalField] internal string ManaProfile;
        [System.Runtime.Serialization.OptionalField] internal double Mana;
        internal double Health, BurnTick, ActionLockRemaining, StormTick;
        internal DevelopmentBurnCheckpoint Burn;
    }

    [Serializable]
    internal sealed class DevelopmentBioExerciseCheckpoint
    {
        internal DevelopmentBioMarkerCheckpoint[] Markers;
        internal Guid[] Selected;
    }
}
