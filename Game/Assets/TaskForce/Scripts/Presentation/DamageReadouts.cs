using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class DamageReadouts
    {
        private const double VisibleSeconds = 1;
        private readonly Dictionary<(string Source, Guid Activation), Entry> entries = new();
        private readonly HashSet<Guid> displayedResults = new();
        private readonly List<(string Source, Guid Activation)> expired = new();
        private GUIStyle labelStyle;

        internal sealed class Entry
        {
            internal string Source { get; }
            internal double Started { get; }
            internal double Amount { get; set; }
            internal bool Critical { get; }

            internal Entry(string source, double started, bool critical)
            {
                Source = source;
                Started = started;
                Critical = critical;
            }
        }

        internal void Clear()
        {
            entries.Clear();
            displayedResults.Clear();
        }

        internal void Record(HealthEffectResult result, double now)
        {
            if (result.Blocked || result.IsPeriodic || result.Classification.Application == GameDamageApplication.Sustained ||
                (result.Classification.Source != GameDamageSource.Skill && !result.IsCritical) ||
                string.IsNullOrEmpty(result.SourceEntityId) || !double.IsFinite(result.HealthDelta) ||
                result.HealthDelta >= 0 || result.EventId == Guid.Empty || !displayedResults.Add(result.EventId)) return;

            var key = (result.SourceEntityId, result.ActivationId ?? result.EventId);
            if (!entries.TryGetValue(key, out var entry))
            {
                entry = new Entry(result.SourceEntityId, now, result.IsCritical);
                entries.Add(key, entry);
            }
            entry.Amount -= result.HealthDelta;
        }

        internal IReadOnlyCollection<Entry> Visible(double now)
        {
            expired.Clear();
            foreach (var pair in entries)
                if (now >= pair.Value.Started + VisibleSeconds) expired.Add(pair.Key);
            foreach (var key in expired) entries.Remove(key);
            return entries.Values;
        }

        internal void Draw(Camera view, IReadOnlyList<SquadUnit> squad, double now)
        {
            var visible = Visible(now);
            if (visible.Count == 0) return;
            labelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            Color previous = GUI.color;
            foreach (var member in squad)
            {
                if (member == null || !member.isActiveAndEnabled || member.HasExtracted) continue;
                Vector3 point = view.WorldToScreenPoint(member.transform.position + Vector3.up * 2.25f);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) continue;
                int row = 0;
                foreach (var entry in visible)
                {
                    if (member.UnitId != entry.Source) continue;
                    float progress = Mathf.Clamp01((float)((now - entry.Started) / VisibleSeconds));
                    GUI.color = entry.Critical ? new Color(1, .78f, .3f, 1 - progress) : new Color(1, 1, 1, 1 - progress);
                    float y = Screen.height - point.y - 62 - row * 18 - progress * 18;
                    GUI.Label(new Rect(point.x - 66, y, 132, 22),
                        entry.Amount.ToString("0.##", CultureInfo.CurrentCulture), labelStyle);
                    row++;
                }
            }
            GUI.color = previous;
        }
    }
}
