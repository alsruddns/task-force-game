using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        internal bool PrepareNextExpedition()
        {
            if (command.TrainingExpedition?.Record == null) return false;
            var next = new DevelopmentRoster(formation, baseStamina);
            next.Formation.TeamName = roster.Formation.TeamName;
            foreach (var member in roster.Formation.Members)
            {
                if (next.Add(member.RoleId, member.Id) != FormationIssue.None ||
                    !next.Selected.Member.TryRename(member.Name)) return false;
                var prior = roster.StateFor(member);
                for (int slot = 0; slot < CommonTraits.Slots; slot++)
                    if (!next.SetDevelopmentTrait(next.Selected, slot, prior.DevelopmentTraitAt(slot))) return false;
                if (member == roster.Formation.Leader) next.Formation.SetLeader(next.Selected.Member);
            }
            if (roster.Selected != null)
                next.Select(next.Formation.Members.First(member => member.Id == roster.Selected.Member.Id));
            permanentNight = command.TrainingEnvironment.World.Snapshot.permanentNight;
            expeditionRequested = true;
            command.EndDevelopmentTraining();
            roster = next;
            investmentOwner = null;
            ResetTrainingExperienceInput();
            message = null;
            rolesScroll = detailScroll = Vector2.zero;
            return true;
        }

        private bool DrawExpeditionStatus()
        {
            var expedition = command.TrainingExpedition;
            if (expedition == null) return false;
            var rescue = expedition.Rescue;
            GUILayout.Label(Local("QA16 비전투 탐사", "QA16 noncombat exploration"));
            if (expedition.Record is { } record)
            {
                var result = record.Rescue;
                GUILayout.Label(UiText.Get("EvacuationResult" + result.Outcome));
                GUILayout.Label($"{Local("탑승", "Boarded")} {result.Extracted}/{result.Members.Count} · " +
                    $"{Local("경과", "Elapsed")} {UiText.MinutesSeconds((int)result.Elapsed)}");
                var timeline = rescue.Snapshot.settings;
                GUILayout.Label($"{Local("도착 예정", "Scheduled arrival")} {UiText.MinutesSeconds((int)timeline.arrivalSeconds)} · " +
                    $"{Local("탑승 마감", "Boarding deadline")} {UiText.MinutesSeconds((int)timeline.closeSeconds)}");
                detailScroll = GUILayout.BeginScrollView(detailScroll, GUILayout.MaxHeight(Screen.height * .55f));
                foreach (var (id, objectiveState) in record.Objectives)
                {
                    string title = id == SurvivalObjectiveRules.Rescue ? Local("알파팀 접촉", "Alpha Team contact") :
                        UiText.Get(SurvivalObjectiveRules.Label(id));
                    string label = objectiveState switch
                    {
                        DevelopmentObjectiveState.Completed => UiText.Get("ObjectiveCompleted"),
                        DevelopmentObjectiveState.Incomplete => Local("미완료", "Incomplete"),
                        _ => Local("미등록", "Not registered")
                    };
                    GUILayout.Label($"{title} · {label}");
                }
                foreach (var row in record.Members)
                {
                    var member = row.Result;
                    GUILayout.Label(SurvivalSettlementText.Member(member.MemberId, member.RoleId, member.RoleLabel,
                        member.State, member.Level, member.Name, member.Leader));
                    GUILayout.Label($"HP {row.Health:0.#}/{row.MaximumHealth} · XP {CheckpointNumber.Xp(member.Experience)} · " +
                        $"AP {row.AttributePoints} · SP {row.SkillPoints}");
                    if (member.PostCapExperience > 0)
                        GUILayout.Label(Local("상한 이후 XP", "Post-cap XP") + $" {CheckpointNumber.Xp(member.PostCapExperience)}");
                }
                GUILayout.EndScrollView();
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
