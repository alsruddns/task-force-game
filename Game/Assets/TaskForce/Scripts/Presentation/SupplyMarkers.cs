using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class SupplyMarkers
    {
        internal static void Draw(Camera camera, IReadOnlyList<SupplyCrate> crates, Func<SupplyCrate, bool> visible = null,
            Func<SupplyCrate, bool> radar = null)
        {
            Color previous = GUI.color;
            foreach (var crate in crates)
            {
                Vector3 point = camera.WorldToScreenPoint(crate.Position + Vector3.up * .5f);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height)
                    continue;
                bool radarOnly = visible != null && !visible(crate);
                if (radarOnly && radar?.Invoke(crate) != true) continue;

                GUI.color = radarOnly ? new Color(.35f, .85f, 1f) :
                    crate.IsEmpty ? Color.gray : new Color(1f, .71f, .26f);
                float y = Screen.height - point.y;
                GUI.DrawTexture(new Rect(point.x - 5, y - 5, 10, 10), Texture2D.whiteTexture);
                UiText.DrawMarker(new Rect(point.x + 8, y - 12, 120, 24),
                    radarOnly ? "RadarItemMarker" : crate.IsEmpty ? "EmptyCrate" : crate.Equipment?.LabelKey ??
                        (crate.ContainsInfectionCure ? "CureCrate" : "SupplyCrate"));
            }
            GUI.color = previous;
        }
    }
}
