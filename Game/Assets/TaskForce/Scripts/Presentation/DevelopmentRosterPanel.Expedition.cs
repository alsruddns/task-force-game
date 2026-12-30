using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private bool DrawExpeditionStatus()
        {
            var expedition = command.TrainingExpedition;
            if (expedition == null) return false;
            var rescue = expedition.Rescue;
            GUILayout.Label(Local("QA16 비전투 탐사", "QA16 noncombat exploration"));
            if (rescue.Result is { } result)
            {
                GUILayout.Label(UiText.Get("EvacuationResult" + result.Outcome));
                GUILayout.Label($"{Local("탑승", "Boarded")} {result.Extracted}/{result.Members.Count} · " +
                    $"{Local("경과", "Elapsed")} {UiText.MinutesSeconds((int)result.Elapsed)}");
                foreach (var member in result.Members)
                {
                    string memberStatus = member.State == EvacuationMemberState.Extracted ? Local("탑승", "Boarded") :
                        member.State == EvacuationMemberState.Dead ? Local("생존하지 못함", "Deceased") : Local("미탑승", "Unboarded");
                    GUILayout.Label($"{member.MemberId}. {member.Name} · {memberStatus}");
                }
                return true;
            }

            string phase = rescue.Phase switch
            {
                EvacuationPhase.Hidden => Local("구조선 위치 공개까지", "Rescue site reveal in"),
                EvacuationPhase.Incoming => Local("구조선 도착까지", "Rescue arrival in"),
                _ => Local("구조선 출항까지", "Boarding closes in")
            };
            GUILayout.Label($"{phase} {UiText.MinutesSeconds((int)Math.Ceiling(rescue.SecondsLeft))}");
            if (rescue.VisibleSite is not Vector3 site) return false;
            GUILayout.Label($"{rescue.VisibleSiteId} · {Local("탑승", "Boarded")} {expedition.BoardedCount}/{roster.Formation.Members.Count}");
            if (GUILayout.Button(Local("구조선 위치 보기", "Focus rescue site")))
                FindFirstObjectByType<RtsCameraController>()?.FocusMapPoint(site);
            GUI.enabled = rescue.CanBoard && !command.DevelopmentTrainingPaused;
            if (GUILayout.Button(Local("선택 대원 탑승", "Board selected members"))) command.BoardSelectedDevelopmentRescue();
            GUI.enabled = true;
            if (command.DevelopmentBoardingStatus is SkillResult status)
                GUILayout.Label(status switch
                {
                    SkillResult.Applied => Local("탑승 완료", "Boarded"),
                    SkillResult.Moving => Local("탑승 지점으로 이동 중", "Moving to the boarding point"),
                    SkillResult.Cancelled => Local("탑승 이동 취소", "Boarding cancelled"),
                    _ => Local("탑승 경로를 확인하세요.", "Check the boarding route.")
                });
            return false;
        }

        private void DrawExpeditionMarker()
        {
            var rescue = command.TrainingExpedition?.Rescue;
            if (rescue?.VisibleSite is not Vector3 site || Camera.main is not Camera camera) return;
            var screen = camera.WorldToScreenPoint(site);
            if (screen.z <= camera.nearClipPlane || ContainsPointer(screen)) return;
            GUI.Box(new Rect(screen.x - 67, Screen.height - screen.y - 22, 134, 24),
                Local("구조선", "Rescue boat") + " · " + rescue.VisibleSiteId);
        }
    }
}
