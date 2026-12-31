using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum TerrainCue { TitanImpact, ColossusLanding }

    internal sealed class TerrainCueBuffer
    {
        internal const int Capacity = 8;
        internal readonly struct Cue
        {
            internal readonly Guid Source;
            internal readonly TerrainCue Kind;
            internal readonly Vector3 Anchor;
            internal readonly double Start, Duration;

            internal Cue(Guid source, TerrainCue kind, Vector3 anchor, double start, double duration)
            {
                Source = source;
                Kind = kind;
                Anchor = anchor;
                Start = start;
                Duration = duration;
            }
        }

        private readonly Cue[] active = new Cue[Capacity];
        internal int Count { get; private set; }
        internal Cue this[int index] => active[index];

        internal bool TryPlay(Guid source, TerrainCue kind, Vector3 anchor, double now)
        {
            double duration = kind switch
            {
                TerrainCue.TitanImpact => .9,
                TerrainCue.ColossusLanding => 1.15,
                _ => 0
            };
            if (source == Guid.Empty || duration == 0 || !CheckpointNumber.Time(now) || !CheckpointNumber.Vector(anchor))
                return false;
            RemoveExpired(now);
            for (int index = 0; index < Count; index++)
                if (active[index].Source == source && active[index].Kind == kind)
                    return false;
            if (Count == Capacity) return false;
            active[Count++] = new Cue(source, kind, anchor, now, duration);
            return true;
        }

        internal void RemoveExpired(double now)
        {
            int kept = 0;
            for (int index = 0; index < Count; index++)
                if (now < active[index].Start + active[index].Duration)
                    active[kept++] = active[index];
            Count = kept;
        }

        internal void Draw(Camera view, double now)
        {
            RemoveExpired(now);
            for (int index = 0; index < Count; index++)
            {
                var cue = active[index];
                float progress = Mathf.Clamp01((float)((now - cue.Start) / cue.Duration));
                CreatureTerrainVisual.DrawImpact(view, cue.Anchor, cue.Kind, progress);
            }
        }
    }

    // Screen-projected terrain accents. These never create world geometry or collision objects.
    internal static class CreatureTerrainVisual
    {
        internal static void DrawWorm(Camera view, Vector3 anchor, AbyssWormEmergencePhase phase, double remaining)
        {
            bool exposed = phase == AbyssWormEmergencePhase.Exposed;
            float progress = exposed
                ? 1 - (float)(remaining / AbyssWormEmergence.ExposureSeconds)
                : 1 - (float)((remaining - AbyssWormEmergence.ExposureSeconds) / AbyssWormEmergence.WarningSeconds);
            float radius = Mathf.Lerp(.65f, 2.6f, exposed ? 1 : progress);
            float opacity = exposed ? 1 - progress : Mathf.Lerp(.35f, .95f, progress);
            Draw(view, anchor, radius, progress, opacity, branches: 6, rim: exposed, flecks: exposed ? 12 : 0);
        }

        internal static void DrawImpact(Camera view, Vector3 anchor, TerrainCue cue, float progress)
        {
            if (cue == TerrainCue.TitanImpact)
                Draw(view, anchor, Mathf.Lerp(1.3f, 6.8f, progress), progress, 1 - progress,
                    branches: 9, rim: false, flecks: 9, dustOnly: true);
            else
                Draw(view, anchor, Mathf.Lerp(1.2f, 2.4f, Mathf.Sqrt(progress)), progress, 1 - progress,
                    branches: 5, rim: true, flecks: 12);
        }

        private static void Draw(Camera view, Vector3 anchor, float radius, float progress, float opacity,
            int branches, bool rim, int flecks, bool dustOnly = false)
        {
            anchor += Vector3.up * .09f;
            Color previous = GUI.color;
            Matrix4x4 matrix = GUI.matrix;

            // A jagged warning grows outward from the ground anchor.
            GUI.color = new Color(.22f, .12f, .07f, opacity);
            for (int i = 0; i < branches; i++)
            {
                float angle = i * (2 * Mathf.PI / branches);
                Vector3 knot = anchor + Direction(angle + .23f) * (radius * .55f);
                DrawStroke(view, anchor + Direction(angle) * .18f, knot, 2, matrix);
                DrawStroke(view, knot, anchor + Direction(angle - .09f) * radius, 2, matrix);
            }
            if (rim)
            {
                // The darker, broken rim remains underneath the drifting dust and stone flecks.
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    DrawStroke(view, anchor + Direction(angle) * radius,
                        anchor + Direction(angle + .43f) * (radius * (i % 2 == 0 ? 1.07f : .92f)), 3, matrix);
                }
            }
            for (int i = 0; i < flecks; i++)
            {
                bool dust = dustOnly || i % 3 == 0;
                Vector3 offset = Direction(i * 2.4f) * (radius * (.42f + progress * .7f));
                offset.y = Mathf.Sin(Mathf.PI * progress) * (dust ? 1.2f : .65f);
                if (!Project(view, anchor + offset, out var point)) continue;
                float size = dust ? Mathf.Lerp(9, 22, progress) : (i % 2 == 0 ? 5 : 3);
                GUI.color = dust ? new Color(.68f, .51f, .33f, .33f * opacity) : new Color(.46f, .33f, .22f, opacity);
                GUI.DrawTexture(new Rect(point.x - size / 2, point.y - size / 2, size, size), Texture2D.whiteTexture);
            }
            GUI.matrix = matrix;
            GUI.color = previous;
        }

        private static Vector3 Direction(float angle) => new(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        private static bool Project(Camera view, Vector3 world, out Vector2 screen)
        {
            var projected = view.WorldToScreenPoint(world);
            screen = new Vector2(projected.x, Screen.height - projected.y);
            return projected.z > 0;
        }

        private static void DrawStroke(Camera view, Vector3 start, Vector3 end, float thickness, Matrix4x4 matrix)
        {
            if (!Project(view, start, out var from) || !Project(view, end, out var to)) return;
            Vector2 delta = to - from;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            GUI.DrawTexture(new Rect(from.x, from.y - thickness * .5f, delta.magnitude, thickness), Texture2D.whiteTexture);
            GUI.matrix = matrix;
        }
    }
}
