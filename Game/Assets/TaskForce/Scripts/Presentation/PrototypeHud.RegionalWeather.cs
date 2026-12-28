using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform disasterMap, mapDistrict, mapSquad;
        private readonly RectTransform[] mapHazards = new RectTransform[4];
        private Text regionalAlert;
        private (bool Korean, WeatherKind Kind, int Level, string Region, int Remaining)? shownRegionalWarning;

        private void CreateRegionalWeatherMap()
        {
            disasterMap = CreatePanel("Regional Weather Minimap", objectivePanel, Vector2.zero,
                new Vector2(0, MinimapTop), new Vector2(180, 180));
            disasterMap.pivot = new Vector2(0, 1);
            disasterMap.GetComponent<Image>().raycastTarget = false;
            var baseOutline = CreateBarPart("Map01 outline", disasterMap, new Color(.35f, .45f, .47f));
            SetMapRect(baseOutline, Vector2.one * .045f, Vector2.one * .955f);
            var interior = CreateBarPart("Map01 surface", disasterMap, new Color(.08f, .135f, .14f));
            SetMapRect(interior, Vector2.one * .055f, Vector2.one * .945f);
            mapDistrict = CreateBarPart("Regional Weather Extent", disasterMap, new Color(.55f, .1f, .06f, .25f));
            for (int i = 0; i < 4; i++)
            {
                var edge = CreateBarPart("Extent border", mapDistrict, new Color(1f, .26f, .19f));
                bool horizontal = i < 2;
                float side = i % 2;
                edge.anchorMin = horizontal ? new Vector2(0, side) : new Vector2(side, 0);
                edge.anchorMax = horizontal ? new Vector2(1, side) : new Vector2(side, 1);
                edge.pivot = Vector2.one * .5f;
                edge.anchoredPosition = Vector2.zero;
                edge.sizeDelta = horizontal ? new Vector2(0, 2) : new Vector2(2, 0);
            }

            mapSquad = CreateBarPart("Squad position", disasterMap, Color.cyan);
            for (int i = 0; i < mapHazards.Length; i++)
                mapHazards[i] = CreateBarPart("Tornado " + (i + 1), disasterMap, new Color(1f, .65f, .26f));
            regionalAlert = CreateLabel("Regional Weather Alert", disasterMap, 0, 184, 310);
            regionalAlert.fontSize = 12;
            regionalAlert.gameObject.SetActive(false);
            disasterMap.gameObject.SetActive(false);
            CreateSideObjectiveHud();
        }

        private static void SetMapRect(RectTransform transform, Vector2 min, Vector2 max)
        {
            transform.anchorMin = min;
            transform.anchorMax = max;
            transform.offsetMin = transform.offsetMax = Vector2.zero;
        }

        private static void SetMapMarker(RectTransform marker, Vector2 normalized, float size)
        {
            SetMapRect(marker, normalized, normalized);
            marker.sizeDelta = Vector2.one * size;
        }

        private static Vector2 MapCoordinates(Rect map, Vector2 position) =>
            Vector2.one * .055f +
            new Vector2(Mathf.InverseLerp(map.xMin, map.xMax, position.x),
                Mathf.InverseLerp(map.yMin, map.yMax, position.y)) * .89f;

        private void RefreshRegionalWeather()
        {
            if (disasterMap == null) return;
            var encounter = command.ActiveEncounter;
            var runtime = encounter?.RegionalWeather;
            var weather = encounter?.Weather;
            if (runtime == null || weather == null || !encounter.RegionalWeatherVisible)
            {
                HideRegionalMinimap();
                return;
            }
            var warning = weather.Warning;
            bool preparing = warning.RegionId != null;
            var shown = preparing ? warning : weather.Active;
            bool found = runtime.TryBounds(shown.RegionId, out var bounds);
            bool visible = command.Display.Shows(HudDisplay.MapWeather) && WeatherCycle.IsRegional(shown.Kind) && found;
            if (sideObjectivePanel == null) disasterMap.gameObject.SetActive(visible);
            if (!visible)
            {
                HideRegionalMinimap();
                return;
            }
            mapDistrict.gameObject.SetActive(true);
            Rect map = runtime.MapBounds;
            SetMapRect(mapDistrict, MapCoordinates(map, bounds.min), MapCoordinates(map, bounds.max));
            var stamp = (UiText.IsKorean, warning.Kind, warning.Level, warning.RegionId, (int)System.Math.Ceiling(warning.Remaining));
            regionalAlert.gameObject.SetActive(preparing);
            if (preparing && shownRegionalWarning != stamp)
            {
                shownRegionalWarning = stamp;
                regionalAlert.text = UiText.Get("WeatherRegionalWarning",
                    UiText.Get("Weather" + warning.Kind), WeatherRegionName(warning.RegionId, UiText.IsKorean), stamp.Item5);
            }

            var member = command.ActiveSkillUnit;
            mapSquad.gameObject.SetActive(member != null && command.Display.Shows(HudDisplay.MapSquad));
            if (member != null)
            {
                var position = member.transform.position;
                SetMapMarker(mapSquad, MapCoordinates(map, new Vector2(position.x, position.z)), 5);
            }
            for (int i = 0; i < mapHazards.Length; i++)
            {
                bool track = !preparing && i < runtime.ActiveCount;
                mapHazards[i].gameObject.SetActive(track);
                if (track) SetMapMarker(mapHazards[i], MapCoordinates(map, runtime.Positions[i]), 5);
            }
        }

        private void HideRegionalMinimap()
        {
            if (sideObjectivePanel == null) disasterMap.gameObject.SetActive(false);
            mapDistrict.gameObject.SetActive(false);
            mapSquad.gameObject.SetActive(false);
            regionalAlert.gameObject.SetActive(false);
            foreach (var hazard in mapHazards) hazard.gameObject.SetActive(false);
        }

        private static string WeatherRegionName(string id, bool korean)
        {
            string key = id switch
            {
                "forward-base" => "WeatherRegionForwardBase",
                "military" => "WeatherRegionMilitary",
                "research" => "WeatherRegionResearch",
                "port" => "WeatherRegionPort",
                "forest-checkpoint" => "WeatherRegionForest",
                "city-hospital" => "WeatherRegionHospital",
                "industry-logistics" => "WeatherRegionIndustry",
                _ => null
            };
            return key == null ? id : UiText.Format(key, korean);
        }
    }
}
