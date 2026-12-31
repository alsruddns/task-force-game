using System;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private const float MinimapTop = -200 - WindRowHeight;
        private const float RadioPanelHeight = 49;
        private RectTransform weatherRadioPanel;
        private Text weatherRadioLabel, waveRadioLabel, dialogueLabel;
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
            dialogueLabel = CreateLabel("Mission Subtitle", weatherRadioPanel, 10, 3, 316);
            PositionTop(dialogueLabel.rectTransform, 10, 3, 316, 43);
            dialogueLabel.fontSize = 13;
            dialogueLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueLabel.supportRichText = false;
            dialogueLabel.raycastTarget = false;
            CreateContextHelp();
            weatherRadioPanel.gameObject.SetActive(false);
        }

        private void RefreshWeatherRadio()
        {
            if (weatherRadioPanel == null) return;
            var encounter = command.ActiveEncounter;
            var message = encounter?.Weather?.Radio ?? default;
            var wave = encounter?.SurvivalWaves?.Notice;
            bool regionalWarning = encounter?.Weather?.Warning.RegionId != null;
            bool showWeather = command.Display.Shows(HudDisplay.Radio) && message.Kind != WeatherCycle.RadioMessageKind.None &&
                (!command.HasMapSettlement || message.Kind != WeatherCycle.RadioMessageKind.Current);
            bool showWave = !command.HasMapSettlement && wave.HasValue && command.Display.Shows(HudDisplay.WaveRadio) &&
                !regionalWarning && !(showWeather && message.Kind == WeatherCycle.RadioMessageKind.Current);
            var subtitle = RefreshMissionSubtitle(encounter, showWave || showWeather || regionalWarning);
            dialogueLabel.gameObject.SetActive(subtitle.HasValue && !command.HasMapSettlement);
            if (subtitle is { } caption)
            {
                string role = caption.RoleId == MissionDialogue.Leader
                    ? UiText.Get("DialogueLeader") : UiText.Role(caption.RoleId, caption.RoleLabel);
                dialogueLabel.text = UiText.Get("DialogueCaption", caption.Name, role, UiText.Get(caption.Key));
                dialogueLabel.font = UiText.DisplayFont;
                dialogueLabel.color = caption.Important ? new Color(1f, .88f, .6f) : Color.white;
            }
            bool help = RefreshContextHelp(encounter, showWave || showWeather || regionalWarning || subtitle.HasValue ||
                (command.HasMapSettlement && !detailsOpen));
            bool visible = showWave || showWeather || (subtitle.HasValue && !command.HasMapSettlement) || help;
            float height = help ? HelpPanelHeight : RadioPanelHeight;
            waveRadioLabel.gameObject.SetActive(showWave);
            weatherRadioLabel.gameObject.SetActive(showWeather && !showWave);
            if (weatherRadioPanel.gameObject.activeSelf != visible || weatherRadioPanel.sizeDelta.y != height)
            {
                weatherRadioPanel.sizeDelta = new Vector2(336, height);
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

        private MissionSubtitles.Line? RefreshMissionSubtitle(Encounter encounter, bool higherPriority)
        {
            if (encounter?.Evacuation == null || encounter.MatchEnded) return null;
            bool blocked = higherPriority || !command.AcceptsWorldInput || Time.timeScale <= 0;
            bool ordinary = command.Display.Shows(HudDisplay.Dialogue);
            bool important = command.Display.Shows(HudDisplay.ImportantDialogue);
            double now = Time.timeAsDouble;
            var active = encounter.Subtitles.Advance(now, blocked, ordinary, important);
            var representative = selection.Selected.Count > 0 ? selection.Selected[0] : null;
            encounter.Subtitles.ObserveSelection(representative?.UnitId, representative?.DeploymentMember?.RoleId,
                representative?.name, representative?.DeploymentMember?.RoleLabel, now,
                ordinary && !blocked && representative?.GetComponent<Combatant>()?.CanUseSkill == true);
            return active ?? encounter.Subtitles.Advance(now, blocked, ordinary, important);
        }

        private void RefreshRadioLayout()
        {
            float top = command.HasMapSettlement ? -8 : MinimapTop - RoamingHudExtension;
            if (evacuationPanel != null && evacuationPanel.gameObject.activeSelf)
            {
                evacuationPanel.anchoredPosition = new Vector2(0, top);
                top -= EvacuationPanelHeight + 5;
            }
            if (weatherRadioPanel != null) weatherRadioPanel.anchoredPosition = new Vector2(0, top);
            if (weatherRadioPanel != null && weatherRadioPanel.gameObject.activeSelf)
                top -= weatherRadioPanel.sizeDelta.y + 5;
            if (regionalAlert != null) regionalAlert.rectTransform.anchoredPosition = new Vector2(0, top);
            if (regionalAlert?.gameObject.activeSelf == true) top -= 24;
            if (sideObjectivePanel != null)
            {
                sideObjectivePanel.anchoredPosition = new Vector2(0, top);
                if (sideObjectivePanel.gameObject.activeSelf) top -= sideObjectivePanel.rect.height + 5;
            }
            if (currentCreatureCounts != null)
                currentCreatureCounts.rectTransform.anchoredPosition = new Vector2(12, top);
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

        internal static string WeatherDisplayName(WeatherCycle.WeatherEvent weather, bool korean)
        {
            string name = UiText.Format("Weather" + weather.Kind, korean);
            if (weather.Level > 0) name = UiText.Format("WeatherRank", korean, name, weather.Level);
            if (!string.IsNullOrEmpty(weather.RegionId))
                name = UiText.Format("WeatherLocation", korean, name, WeatherRegionName(weather.RegionId, korean));
            return name;
        }
    }
}
