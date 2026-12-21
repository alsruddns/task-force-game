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
