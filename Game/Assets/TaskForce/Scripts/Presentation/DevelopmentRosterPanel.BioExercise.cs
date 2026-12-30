using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private int bioExerciseGrade = 1;

        private void DrawBioExercise(bool eligible)
        {
            GUILayout.Label(Local("변이 폭주 연습 표식", "Mutation surge exercise markers"));
            GUI.enabled = eligible && !InvestmentOpen;
            GUILayout.BeginHorizontal();
            for (int grade = 1; grade <= 4; grade++)
            {
                if (GUILayout.Toggle(bioExerciseGrade == grade, $"LV{grade}", GUI.skin.button))
                    bioExerciseGrade = grade;
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button(Local("맵에 연습 표식 등록", "Register a map exercise marker")))
                command.BeginDevelopmentBioMarker(bioExerciseGrade);
            if (command.DevelopmentBioMarkerAiming)
                GUILayout.Label(Local("맵 좌클릭 등록 · 우클릭 또는 Esc 취소", "Left click to register · right click or Esc to cancel"));
            GUILayout.Label(Local($"선택 {command.DevelopmentBioSelectedCount}개 · 높은 LV 우선",
                $"{command.DevelopmentBioSelectedCount} selected · higher LV first"));

            for (int index = 0; index < command.DevelopmentBioMarkers.Count; index++)
            {
                var marker = command.DevelopmentBioMarkers[index];
                bool selected = command.DevelopmentBioMarkerSelected(marker.Id);
                bool toggle = GUILayout.Toggle(selected, $"#{index + 1} LV{marker.Grade}  HP {marker.Health:0.#}");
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
