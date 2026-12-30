using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private bool showEnvironmentParts;
        private Vector2 environmentPartsScroll;

        private void DrawEnvironmentPartControls()
        {
            var parts = command.DevelopmentEnvironmentParts;
            if (parts.Count == 0) return;
            showEnvironmentParts = GUILayout.Toggle(showEnvironmentParts, Local("개발용 맵 파츠", "Development map parts"));
            if (!showEnvironmentParts) return;
            environmentPartsScroll = GUILayout.BeginScrollView(environmentPartsScroll, GUILayout.MaxHeight(150));
            foreach (var part in parts)
            {
                if (part == null || !part.isActiveAndEnabled) continue;
                if (part.kind == EnvironmentPartKind.PassageDoor)
                {
                    GUILayout.Label(new GUIContent(part.name, part.partId));
                    GUILayout.BeginHorizontal();
                    DrawEnvironmentPartState(part, EnvironmentPartState.Open, Local("열기", "Open"));
                    DrawEnvironmentPartState(part, EnvironmentPartState.Closed, Local("닫기", "Close"));
                    GUILayout.EndHorizontal();
                    continue;
                }

                string kind = part.kind switch
                {
                    EnvironmentPartKind.Wall => Local("벽", "Wall"),
                    EnvironmentPartKind.Door => Local("문", "Door"),
                    EnvironmentPartKind.Window => Local("창", "Window"),
                    EnvironmentPartKind.Roof => Local("지붕", "Roof"),
                    _ => part.kind.ToString()
                };
                GUILayout.Label(new GUIContent($"{part.name} · {kind} · {part.Durability}/{part.maximumDurability}", part.partId));
                GUILayout.BeginHorizontal();
                DrawEnvironmentPartState(part, EnvironmentPartState.Intact, Local("정상", "Intact"));
                DrawEnvironmentPartState(part, EnvironmentPartState.Damaged, Local("손상", "Damaged"));
                DrawEnvironmentPartState(part, EnvironmentPartState.Removed, Local("제거", "Removed"));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        private void DrawEnvironmentPartState(EnvironmentPart part, EnvironmentPartState state, string label)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !command.DevelopmentTrainingPaused && part.State != state;
            if (GUILayout.Button(label)) command.SetDevelopmentEnvironmentPartState(part.partId, state);
            GUI.enabled = enabled;
        }
    }
}
