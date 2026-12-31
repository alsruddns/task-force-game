using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        internal static Rect DevelopmentMapScreenRect
        {
            get
            {
                float scale = TrainingDockScale;
                float size = 180 * scale;
                return new Rect((Screen.width - 1280 * scale) * .5f + 12 * scale, 12 * scale, size, size);
            }
        }

        internal bool IsOverDevelopmentMap(Vector2 screen) => Training && DevelopmentMapScreenRect.Contains(screen);

        internal void ReadDevelopmentMapClick(Vector2 screen, bool select, bool move, RtsCameraController camera, bool queued)
        {
            if (!command.DevelopmentMapOrdersAvailable || (!select && !move)) return;
            Rect map = DevelopmentMapScreenRect;
            Rect bounds = command.MinimapLayout.Bounds;
            if (!PrototypeHud.TryMinimapWorldPoint(bounds, map, screen, out var world)) return;
            if (move)
            {
                command.MoveFromDevelopmentMap(world, queued);
                return;
            }

            SquadUnit nearest = null;
            float distance = 7f * 7f;
            foreach (var marker in command.DevelopmentReveals)
                if (UnitCommand.IsDevelopmentScoutMarker(marker.Owner))
                    DrawDevelopmentMapMarker(map, bounds, marker.Center, "○", UiText.Get("InstallationReconRadar"));
            foreach (var unit in command.DevelopmentTrainingUnits)
            {
                if (!unit.isActiveAndEnabled || unit.HasExtracted) continue;
                Vector2 marker = MapScreenPoint(map, bounds, unit.transform.position);
                float delta = (screen - marker).sqrMagnitude;
                if (delta > distance) continue;
                nearest = unit;
                distance = delta;
            }

            if (nearest != null) command.SelectDevelopmentMember(nearest.DeploymentMember);
            else camera?.FocusMapPoint(new Vector3(world.x, 0, world.y));
        }

        private void DrawDevelopmentMap()
        {
            Rect map = DevelopmentMapScreenRect;
            Rect bounds = command.MinimapLayout.Bounds;
            GUI.Box(new Rect(map.xMin, Screen.height - map.yMax, map.width, map.height), GUIContent.none);
            foreach (var (region, point) in command.DevelopmentMapRegions)
            {
                if (command.DevelopmentRegionDiscovered(region.id))
                    DrawDevelopmentMapMarker(map, bounds, point, "•", PrototypeHud.WeatherRegionName(region.id, korean));
            }
            foreach (var site in command.DevelopmentExplorationObjectives)
                if (command.DevelopmentObjectiveVisible(site))
                    DrawDevelopmentMapMarker(map, bounds, site.Point, "□", DevelopmentObjectiveTitle(site));
            if (command.DevelopmentPublicRescuePoint is Vector3 rescue)
                DrawDevelopmentMapMarker(map, bounds, rescue, "◇", Local("구조선", "Rescue boat"));
            foreach (var marker in command.DevelopmentReveals)
                if (UnitCommand.IsDevelopmentScoutMarker(marker.Owner))
                    DrawDevelopmentMapMarker(map, bounds, marker.Center, "○", UiText.Get("InstallationReconRadar"));
            foreach (var unit in command.DevelopmentTrainingUnits)
            {
                if (!unit.isActiveAndEnabled || unit.HasExtracted) continue;
                DrawDevelopmentMapMarker(map, bounds, unit.transform.position,
                    command.IsDevelopmentMemberSelected(unit.DeploymentMember) ? "■" : "▪", null);
            }
            foreach (var site in command.DevelopmentInstallations)
                if (site.Active && site.Kind is InstallationKind.ReconRadar or InstallationKind.TrainingTankSupport)
                    DrawDevelopmentMapMarker(map, bounds, site.transform.position,
                        site.Kind == InstallationKind.ReconRadar ? "○" : "□", null);
            foreach (var marker in command.DevelopmentBioMarkers)
                if (command.DevelopmentSignalShowsMarker(marker))
                    DrawDevelopmentMapMarker(map, bounds, marker.Point, "?", null);
            foreach (var survey in command.DevelopmentUavSurveys())
                DrawDevelopmentMapMarker(map, bounds, survey.Center, "◇", UiText.Get("Qa21UavSurveyMarker"));
            foreach (var crate in command.DevelopmentScannedSupplies())
                DrawDevelopmentMapMarker(map, bounds, crate.Position, "+", null);
            GUILayout.BeginArea(new Rect(map.xMin, Screen.height - map.yMax - 22, map.width, 22));
            GUILayout.Label(UiText.Get("MinimapTitle"));
            GUILayout.EndArea();
        }

        private static Vector2 MapScreenPoint(Rect map, Rect bounds, Vector3 world) =>
            map.min + Vector2.Scale(map.size, PrototypeHud.MapCoordinates(bounds, MapRoute.Flat(world)));

        private static void DrawDevelopmentMapMarker(Rect map, Rect bounds, Vector3 world, string glyph, string label)
        {
            Vector2 point = MapScreenPoint(map, bounds, world);
            float y = Screen.height - point.y - 10;
            GUI.Label(new Rect(point.x - 5, y, 13, 20), glyph);
            if (label == null) return;
            float x = Mathf.Min(point.x + 7, map.xMax - 74);
            GUI.Label(new Rect(x, y, Mathf.Min(100, map.xMax - x), 36), label);
        }
    }
}
