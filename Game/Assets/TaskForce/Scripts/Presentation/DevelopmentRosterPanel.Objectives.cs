using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private void DrawDevelopmentObjectives()
        {
            foreach (var site in command.DevelopmentExplorationObjectives)
            {
                bool visible = command.DevelopmentObjectiveVisible(site);
                if (!visible && !site.Completed) continue;
                string title = UiText.Get(SurvivalObjectiveRules.Label(site.Id));
                GUILayout.Label(site.Completed ? $"{title} · {UiText.Get("ObjectiveCompleted")}" : title);
                if (site.Completed) continue;
                if (GUILayout.Button(Local("지도 위치 보기", "Focus map location")))
                    FindFirstObjectByType<RtsCameraController>()?.FocusMapPoint(site.Point);
                GUI.enabled = command.CanRecordDevelopmentObjective(site) && !InvestmentOpen;
                if (GUILayout.Button(Local("탐사 기록 완료", "Record exploration objective")))
                    command.RecordDevelopmentObjective(site);
                GUI.enabled = true;
            }
        }
    }
}
