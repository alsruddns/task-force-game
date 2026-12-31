using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private int bioExerciseGrade = 1;
        private bool sustainedExerciseMarker;
        private readonly HashSet<Guid> resonanceSelection = new();

        private void DrawBioExercise(bool eligible)
        {
            GUILayout.Label(Local("중립 연습 표식", "Neutral exercise markers"));
            GUI.enabled = eligible && !InvestmentOpen;
            GUILayout.BeginHorizontal();
            for (int grade = 1; grade <= 4; grade++)
            {
                if (GUILayout.Toggle(bioExerciseGrade == grade, $"LV{grade}", GUI.skin.button))
                    bioExerciseGrade = grade;
            }
            GUILayout.EndHorizontal();
            sustainedExerciseMarker = GUILayout.Toggle(sustainedExerciseMarker,
                Local("지속 효과 검증용 HP", "Extra HP for sustained-effect testing"));
            if (GUILayout.Button(Local("맵에 연습 표식 등록", "Register a map exercise marker")))
                command.BeginDevelopmentBioMarker(bioExerciseGrade, sustainedExerciseMarker);
            if (command.DevelopmentBioMarkerAiming)
                GUILayout.Label(Local("맵 좌클릭 등록 · 우클릭 또는 Esc 취소", "Left click to register · right click or Esc to cancel"));
            GUILayout.Label(Local($"선택 {command.DevelopmentBioSelectedCount}개", $"{command.DevelopmentBioSelectedCount} selected"));

            for (int index = 0; index < command.DevelopmentBioMarkers.Count; index++)
            {
                var marker = command.DevelopmentBioMarkers[index];
                if (marker.DisplayPracticeOnly) continue;
                bool selected = command.DevelopmentBioMarkerSelected(marker.Id);
                string status = marker.ActionLockRemaining > 0
                    ? Local($" · 행동불가 {marker.ActionLockRemaining:0.0}s", $" · Action lock {marker.ActionLockRemaining:0.0}s") : "";
                if (marker.StormRemaining > 0) status += Local($" · 폭풍 {marker.StormRemaining:0.0}s", $" · Storm {marker.StormRemaining:0.0}s");
                var burn = marker.BurnStatus;
                if (burn.Stacks > 0) status += Local($" · 화상 {burn.Stacks}/9 {burn.Remaining:0.0}s",
                    $" · Burn {burn.Stacks}/9 {burn.Remaining:0.0}s");
                bool toggle = GUILayout.Toggle(selected, $"#{index + 1} LV{marker.Grade}  HP {marker.Health:0.#}{status}");
                if (toggle != selected) command.SelectDevelopmentBioMarker(marker.Id, toggle);
            }
            GUI.enabled = true;
            if (CurrentSkillMember is { } member && member.ResonanceExercise is { } exercise)
                DrawResonanceExercise(member, exercise, eligible);
        }

        private void DrawResonanceExercise(DevelopmentRosterMember member, (int Limit, int Percent, bool Active) exercise, bool eligible)
        {
            GUILayout.Label(Local("W 공명 수치 연습 · QA16", "W resonance number exercise · QA16"));
            int reference = DevelopmentRosterMember.ResonanceReferenceHp;
            double drain = DevelopmentRosterMember.ResonanceEnergyPerSecond;
            GUILayout.Label(Local($"연습 기준 HP {reference} × {exercise.Percent}% · 표식 최대 {exercise.Limit}개 · 켜짐 상태 MP {drain:0.#}/초",
                $"Practice HP {reference} × {exercise.Percent}% · Up to {exercise.Limit} markers · {drain:0.#} MP/s while on"));
            GUILayout.Label(exercise.Active ? Local("W 켜짐", "W on") : Local("W를 켜면 수치 연습을 할 수 있습니다.", "Turn on W to run the exercise."));
            bool canEdit = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused;
            for (int index = 0; index < command.DevelopmentBioMarkers.Count; index++)
            {
                var marker = command.DevelopmentBioMarkers[index];
                if (marker.DisplayPracticeOnly || marker.Health <= 0)
                {
                    resonanceSelection.Remove(marker.Id);
                    continue;
                }
                bool selected = resonanceSelection.Contains(marker.Id);
                GUI.enabled = canEdit && (selected || resonanceSelection.Count < exercise.Limit);
                bool toggle = GUILayout.Toggle(selected, $"#{index + 1}  HP {marker.Health:0.#}");
                if (toggle && !selected) resonanceSelection.Add(marker.Id);
                else if (!toggle && selected) resonanceSelection.Remove(marker.Id);
            }
            GUI.enabled = canEdit && member.CanApplyResonanceExercise && resonanceSelection.Count > 0;
            if (GUILayout.Button(Local("선택한 표식에 수치 적용", "Apply values to selected markers")) && lastSkillCommandFrame != Time.frameCount)
            {
                lastSkillCommandFrame = Time.frameCount;
                var result = command.ApplyDevelopmentResonanceExercise(new List<Guid>(resonanceSelection));
                message = SkillMessage(result);
                if (result == SkillResult.Applied) resonanceSelection.Clear();
            }
            GUI.enabled = true;
        }

        private void DrawManaPractice()
        {
            if (GUILayout.Button(UiText.Get("Qa21PlaceManaPractice150")))
                command.BeginDevelopmentManaPracticeMarker(Map01MonsterDesignCatalog.HunterId);
            if (GUILayout.Button(UiText.Get("Qa21PlaceManaPractice250")))
                command.BeginDevelopmentManaPracticeMarker(Map01MonsterDesignCatalog.TitanId);
            if (GUILayout.Button(UiText.Get("Qa21PlaceManaPracticeZero")))
                command.BeginDevelopmentManaPracticeMarker(Map01MonsterDesignCatalog.CreeperId);
            foreach (var marker in command.DevelopmentBioMarkers)
                if (marker.ManaProfile != null)
                    GUILayout.Label(UiText.Get("Qa21ManaPracticeStatus", marker.Mana, marker.MaximumMana));
        }

        private void DrawBioExerciseWorld()
        {
            if (command.DevelopmentBioMarkers.Count == 0 || Camera.main is not Camera camera) return;
            for (int index = 0; index < command.DevelopmentBioMarkers.Count; index++)
            {
                var marker = command.DevelopmentBioMarkers[index];
                if (marker.SignalPractice && !command.DevelopmentSignalShowsMarker(marker)) continue;
                if (marker.ManaProfile != null && CurrentSkillMember?.Design?.Signal == null) continue;
                var screen = camera.WorldToScreenPoint(marker.Point);
                if (screen.z < camera.nearClipPlane || ContainsPointer(screen)) continue;
                string selected = command.DevelopmentBioMarkerSelected(marker.Id) ? "✓ " : "";
                GUI.Box(new Rect(screen.x - 48, Screen.height - screen.y - 25, 96, 25), marker.SignalPractice
                    ? UiText.Get("Qa21SignalPracticeMarker") : marker.ManaProfile != null
                        ? $"MP {marker.Mana:0.#}/{marker.MaximumMana}" : $"{selected}#{index + 1} LV{marker.Grade}");
            }
        }
    }
}
