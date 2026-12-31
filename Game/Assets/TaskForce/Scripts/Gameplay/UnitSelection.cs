using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class UnitSelection : MonoBehaviour
    {
        [SerializeField] private SquadUnit[] initialUnits = Array.Empty<SquadUnit>();

        private readonly List<SquadUnit> registered = new();
        private readonly List<SquadUnit> selected = new();
        private readonly HashSet<SquadUnit> membership = new();
        private readonly List<SquadUnit> matches = new();
        private readonly SquadUnit[][] groups = new SquadUnit[10][];

        internal void SetGroup(int slot) => groups[slot] = selected.ToArray();

        internal bool GroupContains(int slot, SquadUnit member) =>
            groups[slot] != null && Array.IndexOf(groups[slot], member) >= 0;

        internal void ClearGroup(int slot) => groups[slot] = null;
        internal void ClearGroups() => Array.Clear(groups, 0, groups.Length);

        internal int GroupCount(int slot)
        {
            int count = 0;
            if (groups[slot] != null)
                foreach (var unit in groups[slot])
                    if (Selectable(unit)) count++;
            return count;
        }

        internal void CycleSelectedFirst()
        {
            if (selected.Count < 2) return;
            var first = selected[0];
            selected.RemoveAt(0);
            selected.Add(first);
            SelectionChanged?.Invoke();
        }

        internal void SelectSquad() => SelectUnits(registered);
        internal void SelectGroup(int slot) => SelectUnits(groups[slot] ?? Array.Empty<SquadUnit>());

        private bool Selectable(SquadUnit unit) => unit != null && unit.isActiveAndEnabled && registered.Contains(unit);

        private void SelectUnits(IEnumerable<SquadUnit> units)
        {
            matches.Clear();
            foreach (var unit in units)
                if (Selectable(unit)) matches.Add(unit);
            ApplyMatches(false);
        }

        internal SquadGroupCheckpoint[] CaptureGroups(Func<SquadUnit, string> memberId = null)
        {
            var result = new List<SquadGroupCheckpoint>();
            for (int slot = 0; slot < groups.Length; slot++)
            {
                var group = groups[slot];
                if (group == null || group.Length == 0) continue;
                var ids = new List<string>();
                foreach (var unit in group)
                    if (unit != null && registered.Contains(unit)) ids.Add(memberId == null ? unit.UnitId : memberId(unit));
                if (ids.Count > 0) result.Add(new SquadGroupCheckpoint { slot = slot, members = ids.ToArray() });
            }
            return result.ToArray();
        }

        internal void RestoreGroups(SquadGroupCheckpoint[] saved, IReadOnlyDictionary<string, Combatant> actors) =>
            RestoreGroups(saved, id => actors[id].InstallationOwner);

        internal void RestoreGroups(SquadGroupCheckpoint[] saved, Func<string, SquadUnit> findUnit)
        {
            ClearGroups();
            if (saved == null) return;
            foreach (var group in saved)
                groups[group.slot] = Array.ConvertAll(group.members, id => findUnit(id));
        }

        public IReadOnlyList<SquadUnit> Units => registered;
        public IReadOnlyList<SquadUnit> Selected => selected;
        public event Action SelectionChanged;

        private void Awake()
        {
            foreach (SquadUnit unit in initialUnits)
                Register(unit);
        }

        public void Register(SquadUnit unit)
        {
            if (unit == null || string.IsNullOrWhiteSpace(unit.UnitId))
                throw new ArgumentException("A selectable unit must have a stable, non-empty ID.");
            if (registered.Contains(unit))
                return;
            if (registered.Exists(existing => existing.UnitId == unit.UnitId))
                throw new ArgumentException($"Duplicate selectable unit ID: {unit.UnitId}");

            registered.Add(unit);
            unit.Disabled += DeselectUnavailable;
            unit.Destroyed += Unregister;
        }

        public void Unregister(SquadUnit unit)
        {
            if (!registered.Remove(unit))
                return;

            unit.Disabled -= DeselectUnavailable;
            unit.Destroyed -= Unregister;
            RemoveInternal(unit);
            SelectionChanged?.Invoke();
        }

        public void SelectSingle(SquadUnit unit, bool toggle)
        {
            matches.Clear();
            if (unit != null && unit.isActiveAndEnabled && registered.Contains(unit))
                matches.Add(unit);
            ApplyMatches(toggle);
        }

        public void SelectRectangle(Camera camera, Rect rectangle, bool toggle)
        {
            matches.Clear();
            foreach (SquadUnit unit in registered)
            {
                if (unit == null || !unit.isActiveAndEnabled)
                    continue;

                Vector3 point = camera.WorldToScreenPoint(unit.SelectionPoint);
                if (point.z >= camera.nearClipPlane && point.z <= camera.farClipPlane &&
                    SelectionGeometry.Contains(rectangle, point))
                    matches.Add(unit);
            }

            ApplyMatches(toggle);
        }

        public void Clear()
        {
            if (ClearInternal())
                SelectionChanged?.Invoke();
        }

        private void ApplyMatches(bool toggle)
        {
            bool changed = !toggle && ClearInternal();

            foreach (SquadUnit unit in matches)
            {
                if (toggle && membership.Contains(unit))
                    changed |= RemoveInternal(unit);
                else if (membership.Add(unit))
                {
                    selected.Add(unit);
                    unit.SetSelected(true);
                    changed = true;
                }
            }

            if (changed)
                SelectionChanged?.Invoke();
        }

        private bool ClearInternal()
        {
            if (selected.Count == 0)
                return false;

            foreach (SquadUnit unit in selected)
            {
                if (unit != null)
                    unit.SetSelected(false);
            }
            selected.Clear();
            membership.Clear();
            return true;
        }

        private bool RemoveInternal(SquadUnit unit)
        {
            if (!membership.Remove(unit))
                return false;

            selected.Remove(unit);
            if (unit != null)
                unit.SetSelected(false);
            return true;
        }

        private void DeselectUnavailable(SquadUnit unit)
        {
            if (RemoveInternal(unit))
                SelectionChanged?.Invoke();
        }

        private void OnDestroy()
        {
            foreach (SquadUnit unit in registered)
            {
                if (unit != null)
                {
                    unit.Disabled -= DeselectUnavailable;
                    unit.Destroyed -= Unregister;
                }
            }
            ClearInternal();
        }
    }
}
