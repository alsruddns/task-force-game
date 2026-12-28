using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform survivalWavesPanel;
        private Text survivalWaveTimer, survivalWaveCounts;
        private readonly StringBuilder waveLines = new();
        private (bool Korean, int Wave, int Next, bool Stopped, int Planned, int Created, int Defeated)? shownSurvivalWaves;

        private void CreateSurvivalWavePanel()
        {
            survivalWavesPanel = CreatePanel("Survival Wave Panel", objectivePanel, Vector2.zero,
                new Vector2(0, -82), new Vector2(336, 113));
            survivalWavesPanel.pivot = new Vector2(0, 1);
            survivalWavesPanel.GetComponent<Image>().raycastTarget = false;
            survivalWaveTimer = CreateLabel("Survival Wave Timer", survivalWavesPanel, 12, 4, 310);
            survivalWaveCounts = CreateLabel("Survival Wave Counts", survivalWavesPanel, 12, 26, 312);
            survivalWaveCounts.fontSize = 12;
            PositionTop(survivalWaveCounts.rectTransform, 12, 26, 312, 83);
            survivalWavesPanel.gameObject.SetActive(false);
        }

        private void RefreshSurvivalWaves()
        {
            var encounter = command.ActiveEncounter;
            if (survivalWavesPanel == null || encounter == null) return;
            if (!survivalWavesPanel.gameObject.activeSelf) survivalWavesPanel.gameObject.SetActive(true);
            var run = encounter.SurvivalWaves;
            if (run == null)
            {
                survivalWaveTimer.text = UiText.Get("SurvivalWavesUnavailable", encounter.ValidSurvivalPoints,
                    SurvivalWaveRun.CandidateCount);
                survivalWaveCounts.text = "";
                return;
            }

            int seconds = (int)Math.Ceiling(run.SecondsUntilNext ?? -1);
            var stamp = (UiText.IsKorean, run.Wave, seconds, run.Stopped, run.Planned.Total, run.Generated.Total, run.Defeated.Total);
            if (shownSurvivalWaves == stamp) return;
            shownSurvivalWaves = stamp;
            survivalWaveTimer.text = run.Stopped ? UiText.Get("SurvivalWavesStopped") :
                seconds >= 0 ? UiText.Get("SurvivalWavesNext", run.Wave + 1, seconds / 60, seconds % 60) :
                UiText.Get(run.Complete ? "SurvivalWavesComplete" : "SurvivalWavesFinalSpawning");

            waveLines.Clear();
            waveLines.AppendLine(UiText.Get("SurvivalWavesHeading"));
            for (int grade = 1; grade <= 4; grade++)
            {
                if (grade > 1) waveLines.AppendLine();
                waveLines.Append(UiText.Get("SurvivalWavesGrade", grade, run.Planned.Get(grade), run.Generated.Get(grade),
                    run.Active.Get(grade), run.Defeated.Get(grade)));
            }
            survivalWaveCounts.text = waveLines.ToString();
        }
    }
}
