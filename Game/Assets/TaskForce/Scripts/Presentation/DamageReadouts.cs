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
            internal double Amount { get; private set; }
            internal bool Critical { get; private set; }
            internal bool Explosive { get; private set; }

            internal Entry(string source, double started)
            {
                Source = source;
                Started = started;
            }

            internal void Accumulate(HealthEffectResult result)
            {
                Amount -= result.HealthDelta;
                Critical |= result.IsCritical;
                Explosive |= result.Classification.Type == GameDamageType.Explosive;
            }

            internal (string Text, Color Tint) Presentation(ColorVisionMode mode, float alpha)
            {
                string number = Amount.ToString("0.##", CultureInfo.CurrentCulture);
                if (Explosive) number = $"[{UiText.DamageGlyph(GameDamageType.Explosive)}] {number}";
                if (Critical) number = "! " + number;
                Color tint = Color.white;
                if (Critical || Explosive)
                    tint = mode == ColorVisionMode.Off ? new Color(1, .25f, .25f) : ColorVisionPalette.For(mode).Effect;
                tint.a = alpha;
                return (number, tint);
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
                entry = new Entry(result.SourceEntityId, now);
                entries.Add(key, entry);
            }
            entry.Accumulate(result);
        }

        internal IReadOnlyCollection<Entry> Visible(double now)
        {
            expired.Clear();
            foreach (var pair in entries)
                if (now >= pair.Value.Started + VisibleSeconds) expired.Add(pair.Key);
            foreach (var key in expired) entries.Remove(key);
            return entries.Values;
        }

        internal void Draw(Camera view, IReadOnlyList<SquadUnit> squad, double now, ColorVisionMode mode)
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
                    var (number, tint) = entry.Presentation(mode, 1 - progress);
                    GUI.color = tint;
                    float y = Screen.height - point.y - 62 - row * 18 - progress * 18;
                    GUI.Label(new Rect(point.x - 66, y, 132, 22), number, labelStyle);
                    row++;
                }
            }
            GUI.color = previous;
        }
    }
}
