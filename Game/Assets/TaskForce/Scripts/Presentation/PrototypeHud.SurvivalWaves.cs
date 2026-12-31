using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private RectTransform survivalWavesPanel;
        private Text survivalWaveTimer, survivalWaveCounts, roamingCounts, currentCreatureCounts;
        private (int, int, int, int)? shownCreatureCounts;
        private float nextCreatureCountRefresh;
        private (bool Korean, int Planned, int Created, int Defeated, int Skipped)? shownRoaming;
        private float RoamingHudExtension => roamingCounts != null && roamingCounts.gameObject.activeSelf ? 43 : 0;
        private readonly StringBuilder waveLines = new();
        private (bool Korean, int Wave, int Next, bool Stopped, bool Spawning, int Planned, int Created, int Defeated)? shownSurvivalWaves;

        private void CreateSurvivalWavePanel()
        {
            if (command.HasMapSettlement)
            {
                currentCreatureCounts = CreateLabel("Current monster counts", objectivePanel, 12, 0, 310);
                var row = currentCreatureCounts.rectTransform;
                row.anchorMin = row.anchorMax = Vector2.zero;
                currentCreatureCounts.raycastTarget = false;
                currentCreatureCounts.gameObject.SetActive(false);
                return;
            }
            survivalWavesPanel = CreatePanel("Survival Wave Panel", objectivePanel, Vector2.zero,
                new Vector2(0, -82 - WindRowHeight), new Vector2(336, 113));
            survivalWavesPanel.pivot = new Vector2(0, 1);
            survivalWavesPanel.GetComponent<Image>().raycastTarget = false;
            survivalWaveTimer = CreateLabel("Survival Wave Timer", survivalWavesPanel, 12, 4, 310);
            survivalWaveCounts = CreateLabel("Survival Wave Counts", survivalWavesPanel, 12, 26, 312);
            survivalWaveCounts.fontSize = 12;
            PositionTop(survivalWaveCounts.rectTransform, 12, 26, 312, 83);
            roamingCounts = CreateLabel("Roaming Enemy Counts", survivalWavesPanel, 12, 113, 312);
            roamingCounts.fontSize = 12;
            PositionTop(roamingCounts.rectTransform, 12, 113, 312, 40);
            roamingCounts.gameObject.SetActive(false);
            survivalWavesPanel.gameObject.SetActive(false);
        }

        private void RefreshRoamingCounts(RoamingRun roaming)
        {
            bool visible = roaming != null;
            if (roamingCounts.gameObject.activeSelf != visible)
            {
                roamingCounts.gameObject.SetActive(visible);
                survivalWavesPanel.sizeDelta = new Vector2(336, 113 + RoamingHudExtension);
                RefreshRadioLayout();
            }
            if (!visible) return;
            var stamp = (UiText.IsKorean, roaming.Planned, roaming.Created, roaming.Defeated, roaming.Skipped);
            if (shownRoaming == stamp) return;
            shownRoaming = stamp;
            roamingCounts.text = UiText.Get("RoamingCounts", roaming.Planned, roaming.Created, roaming.Active,
                roaming.Defeated, roaming.Skipped);
        }

        private void RefreshCurrentCreatureCounts(Encounter encounter)
        {
            if (encounter == null || Time.unscaledTime < nextCreatureCountRefresh) return;
            nextCreatureCountRefresh = Time.unscaledTime + .25f;
            int first = 0, second = 0, third = 0, fourth = 0;
            foreach (var actor in encounter.Actors)
            {
                if (actor == null || !actor.Alive || actor.Monster == null) continue;
                switch (actor.Monster.Grade)
                {
                    case 1: first++; break;
                    case 2: second++; break;
                    case 3: third++; break;
                    case 4: fourth++; break;
                }
            }
            var counts = (first, second, third, fourth);
            if (shownCreatureCounts == counts) return;
            shownCreatureCounts = counts;
            currentCreatureCounts.text = $"{first} / {second} / {third} / {fourth}";
            currentCreatureCounts.gameObject.SetActive(true);
            RefreshRadioLayout();
        }

        private void RefreshSurvivalWaves()
        {
            var encounter = command.ActiveEncounter;
            if (currentCreatureCounts != null)
            {
                RefreshCurrentCreatureCounts(encounter);
                return;
            }
            if (survivalWavesPanel == null || encounter == null) return;
            if (!survivalWavesPanel.gameObject.activeSelf) survivalWavesPanel.gameObject.SetActive(true);
            RefreshRoamingCounts(encounter.Roaming);
            var run = encounter.SurvivalWaves;
            if (run == null)
            {
                survivalWaveTimer.text = UiText.Get("SurvivalWavesUnavailable", encounter.ValidSurvivalPoints,
                    SurvivalWaveRun.CandidateCount);
                survivalWaveCounts.text = "";
                return;
            }

            int seconds = (int)Math.Ceiling(run.SecondsUntilNext ?? -1);
            var stamp = (UiText.IsKorean, run.Wave, seconds, run.Stopped, run.Spawning, run.Planned.Total, run.Generated.Total, run.Defeated.Total);
            if (shownSurvivalWaves == stamp) return;
            shownSurvivalWaves = stamp;
            survivalWaveTimer.text = run.Stopped ? UiText.Get("SurvivalWavesStopped") :
                seconds >= 0 ? UiText.Get(run.Spawning ? "SurvivalWavesSpawning" : "SurvivalWavesNext",
                    run.Wave + 1, seconds / 60, seconds % 60, run.Wave) :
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
