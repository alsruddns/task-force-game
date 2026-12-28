using System;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float MinimapTop = -200;
        private const float RadioPanelHeight = 49;
        private RectTransform weatherRadioPanel;
        private Text weatherRadioLabel, waveRadioLabel;
        private (bool Korean, int Wave, int Seconds, bool Final)? shownWaveRadio;
        private (bool Korean, WeatherCycle.RadioMessageKind Kind, int Interval, WeatherKind WeatherKind,
            int Level, string Region, int Seconds)? shownRadio;

        private void CreateWeatherRadioPanel()
        {
            weatherRadioPanel = CreatePanel("Weather Radio Panel", objectivePanel, Vector2.zero,
                new Vector2(0, MinimapTop), new Vector2(336, RadioPanelHeight));
            weatherRadioPanel.pivot = new Vector2(0, 1);
            weatherRadioPanel.GetComponent<Image>().raycastTarget = false;
            weatherRadioLabel = CreateLabel("Weather Radio Message", weatherRadioPanel, 10, 4, 316);
            PositionTop(weatherRadioLabel.rectTransform, 10, 4, 316, 41);
            weatherRadioLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            weatherRadioLabel.raycastTarget = false;
            waveRadioLabel = CreateLabel("Wave Radio Message", weatherRadioPanel, 10, 4, 316);
            PositionTop(waveRadioLabel.rectTransform, 10, 4, 316, 41);
            waveRadioLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            waveRadioLabel.raycastTarget = false;
            weatherRadioPanel.gameObject.SetActive(false);
        }

        private void RefreshWeatherRadio()
        {
            if (weatherRadioPanel == null) return;
            var encounter = command.ActiveEncounter;
            var message = encounter?.Weather?.Radio ?? default;
            var wave = encounter?.SurvivalWaves?.Notice;
            bool regionalWarning = encounter?.Weather?.Warning.RegionId != null;
            bool showWeather = command.Display.Shows(HudDisplay.Radio) && message.Kind != WeatherCycle.RadioMessageKind.None;
            bool showWave = wave.HasValue && command.Display.Shows(HudDisplay.WaveRadio) &&
                !regionalWarning && !(showWeather && message.Kind == WeatherCycle.RadioMessageKind.Current);
            bool visible = showWave || showWeather;
            waveRadioLabel.gameObject.SetActive(showWave);
            weatherRadioLabel.gameObject.SetActive(showWeather && !showWave);
            if (weatherRadioPanel.gameObject.activeSelf != visible)
            {
                weatherRadioPanel.gameObject.SetActive(visible);
                RefreshRadioLayout();
            }
            bool korean = UiText.IsKorean;
            if (showWave && wave is { } notice)
            {
                var waveStamp = (korean, notice.Wave, notice.Seconds, notice.Final);
                if (shownWaveRadio != waveStamp)
                {
                    shownWaveRadio = waveStamp;
                    waveRadioLabel.text = notice.Final
                        ? UiText.Get("WaveRadioFinal", notice.Seconds)
                        : UiText.Get("WaveRadioUpcoming", notice.Wave, notice.Seconds);
                }
                return;
            }
            if (!showWeather) return;

            var weather = message.Weather;
            var stamp = (korean, message.Kind, message.Interval, weather.Kind, weather.Level, weather.RegionId, ForecastSeconds(message));
            if (shownRadio == stamp) return;
            shownRadio = stamp;
            weatherRadioLabel.text = FormatWeatherRadio(message, korean);
        }

        private void RefreshRadioLayout()
        {
            float top = MinimapTop - RoamingHudExtension;
            if (evacuationPanel != null && evacuationPanel.gameObject.activeSelf)
            {
                evacuationPanel.anchoredPosition = new Vector2(0, top);
                top -= EvacuationPanelHeight + 5;
            }
            if (weatherRadioPanel != null) weatherRadioPanel.anchoredPosition = new Vector2(0, top);
            if (disasterMap != null)
                disasterMap.anchoredPosition = new Vector2(0, top -
                    (weatherRadioPanel != null && weatherRadioPanel.gameObject.activeSelf ? RadioPanelHeight + 5 : 0));
        }

        private static int ForecastSeconds(WeatherCycle.RadioMessage message) =>
            message.Kind == WeatherCycle.RadioMessageKind.Forecast ? (int)Math.Ceiling(message.Weather.Remaining) : 0;

        internal static string FormatWeatherRadio(WeatherCycle.RadioMessage message, bool korean)
        {
            string name = WeatherDisplayName(message.Weather, korean);
            return message.Kind == WeatherCycle.RadioMessageKind.Forecast
                ? UiText.Format("WeatherRadioForecast", korean, name, ForecastSeconds(message))
                : UiText.Format("WeatherRadioCurrent", korean, name);
        }

        private static string WeatherDisplayName(WeatherCycle.WeatherEvent weather, bool korean)
        {
            string name = UiText.Format("Weather" + weather.Kind, korean);
            if (weather.Level > 0) name = UiText.Format("WeatherRank", korean, name, weather.Level);
            if (!string.IsNullOrEmpty(weather.RegionId))
                name = UiText.Format("WeatherLocation", korean, name, WeatherRegionName(weather.RegionId, korean));
            return name;
        }
    }
}
