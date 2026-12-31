using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private string DevelopmentObjectiveTitle(SurvivalObjectives.Site site) => site.Id == SurvivalObjectiveRules.Rescue
            ? Local("알파팀 접촉", "Alpha Team contact") : UiText.Get(SurvivalObjectiveRules.Label(site.Id));

        private void DrawDevelopmentObjectives()
        {
            foreach (var site in command.DevelopmentExplorationObjectives)
            {
                bool visible = command.DevelopmentObjectiveVisible(site);
                if (!visible && !site.Completed) continue;
                string title = DevelopmentObjectiveTitle(site);
                GUILayout.Label(site.Completed ? $"{title} · {UiText.Get("ObjectiveCompleted")}" : title);
                if (site.Completed) continue;
                if (GUILayout.Button(Local("지도 위치 보기", "Focus map location")))
                    FindFirstObjectByType<RtsCameraController>()?.FocusMapPoint(site.Point);
                if (site.Id == SurvivalObjectiveRules.Research)
                {
                    string status = command.DevelopmentResearchStatus switch
                    {
                        SkillResult.Moving => "ObjectiveApproaching",
                        SkillResult.NoPath => "ObjectiveNoRoute",
                        SkillResult.Cancelled => "ObjectiveOrderCancelled",
                        _ => null
                    };
                    if (status != null) GUILayout.Label(UiText.Get(status));
                    GUI.enabled = command.CanRequestDevelopmentObjective(site) && !InvestmentOpen;
                    if (GUILayout.Button(UiText.Get("ObjectiveInteract")))
                        command.RequestDevelopmentResearch(site);
                    GUI.enabled = true;
                    continue;
                }
                GUI.enabled = command.CanRecordDevelopmentObjective(site) && !InvestmentOpen;
                if (GUILayout.Button(Local("탐사 기록 완료", "Record exploration objective")))
                    command.RecordDevelopmentObjective(site);
                GUI.enabled = true;
            }
            GUILayout.Label(UiText.Get(SurvivalObjectiveRules.Label(SurvivalObjectiveRules.Facility)) + " · " +
                Local("훈련용 상호작용 미등록", "Training interaction pending"));
        }
    }
}
