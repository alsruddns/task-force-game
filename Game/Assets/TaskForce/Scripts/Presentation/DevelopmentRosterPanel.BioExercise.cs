using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private int bioExerciseGrade = 1;
        private bool sustainedExerciseMarker;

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
        }

        private void DrawBioExerciseWorld()
        {
            if (command.DevelopmentBioMarkers.Count == 0 || Camera.main is not Camera camera) return;
            for (int index = 0; index < command.DevelopmentBioMarkers.Count; index++)
            {
                var marker = command.DevelopmentBioMarkers[index];
                var screen = camera.WorldToScreenPoint(marker.Point);
                if (screen.z < camera.nearClipPlane || ContainsPointer(screen)) continue;
                string selected = command.DevelopmentBioMarkerSelected(marker.Id) ? "✓ " : "";
                GUI.Box(new Rect(screen.x - 48, Screen.height - screen.y - 25, 96, 25), $"{selected}#{index + 1} LV{marker.Grade}");
            }
        }
    }
}
