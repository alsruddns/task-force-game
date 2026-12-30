using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentRosterPanel : MonoBehaviour
    {
        internal const string LaunchArgument = "-tfQa16";
        private DevelopmentRoster roster;
        private FormationSettings formation;
        private float baseStamina;
        private string message;
        private Vector2 rolesScroll, detailScroll;
        private GUISkin skin;
        private bool korean;

        internal DevelopmentRoster Roster => roster;

        internal static bool Requested(string[] arguments) =>
            Array.IndexOf(arguments, LaunchArgument) >= 0;

        internal void Open(FormationSettings settings, float stamina)
        {
            formation = settings;
            baseStamina = stamina;
            ResetRoster();
        }

        private void ResetRoster()
        {
            roster = new DevelopmentRoster(formation, baseStamina);
            message = null;
            rolesScroll = detailScroll = Vector2.zero;
        }

        private void Update() => roster?.Advance(Time.unscaledDeltaTime);

        private void OnGUI()
        {
            if (roster == null) return;
            GUI.depth = -1000;
            var original = GUI.skin;
            if (skin == null)
            {
                korean = UiText.KoreanAvailable;
                skin = Instantiate(original);
                skin.font = UiText.UserInputFont;
                skin.label.font = skin.button.font = skin.font;
                skin.label.wordWrap = true;
            }
            GUI.skin = skin;
            var color = GUI.color;
            GUI.color = new Color(.055f, .08f, .105f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = color;
            GUILayout.BeginArea(new Rect(18, 16, Screen.width - 36, Screen.height - 32));
            GUILayout.Label(Local("QA16 개발 편성", "QA16 development roster"));
            GUILayout.Label(Local("이 세션은 메모리에서만 실행됩니다. 계정·경기 저장과 맵 출격은 비활성입니다.",
                "This session is memory-only. Account progress, match saves and map deployment are disabled."));
            GUILayout.BeginHorizontal();
            DrawRoster(Mathf.Clamp(Screen.width * .37f, 190, 410));
            DrawSelected();
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            if (GUILayout.Button(Local("종료", "Quit"), GUILayout.Width(120))) Application.Quit();
            GUILayout.EndArea();
            GUI.skin = original;
        }

        private void DrawRoster(float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            if (!roster.Started)
            {
                rolesScroll = GUILayout.BeginScrollView(rolesScroll, GUILayout.Height(Mathf.Max(100, Screen.height * .32f)));
                foreach (var role in roster.Roles)
                {
                    var design = roster.Design(role.id);
                    string label = design == null ? UiText.Role(role.id, role.label) : korean ? design.Korean : design.English;
                    if (GUILayout.Button($"{label}  [{role.id}]")) Show(roster.Add(role.id));
                }
                GUILayout.EndScrollView();
            }

            GUILayout.Label(Local("편성", "Squad") + $" ({roster.Formation.Members.Count}/{formation.maxSquadSize})");
            foreach (var member in roster.Formation.Members)
            {
                var design = roster.Design(member.RoleId);
                string label = design == null ? UiText.Role(member.RoleId, member.RoleLabel) : korean ? design.Korean : design.English;
                string selected = roster.Selected?.Member == member ? "▸ " : "";
                string leader = roster.Formation.Leader == member ? Local(" (리더)", " (leader)") : "";
                if (GUILayout.Button($"{selected}{member.Id}. {label}{leader}")) roster.Select(member);
            }

            if (roster.Started)
            {
                if (GUILayout.Button(Local("새 편성", "New roster"))) ResetRoster();
            }
            else
            {
                GUI.enabled = roster.Selected != null;
                if (GUILayout.Button(Local("선택 대원 제거", "Remove selected"))) roster.RemoveSelected();
                if (GUILayout.Button(Local("선택 대원을 리더로", "Make selected leader"))) roster.Formation.SetLeader(roster.Selected.Member);
                if (GUILayout.Button(Local("개발 세션 시작", "Start development session"))) Show(roster.Start());
                GUI.enabled = true;
            }
            GUILayout.EndVertical();
        }

        private void DrawSelected()
        {
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            var state = roster.Selected;
            if (state == null)
            {
                GUILayout.Label(Local("병과를 선택해 대원을 추가하세요.", "Select a class to add a squad member."));
            }
            else
            {
                GUILayout.Label(state.Member.RoleId);
                GUILayout.Label($"HP {state.Health:0.#}/{state.MaximumHealth}   MP {state.Energy:0.#}/{state.MaximumEnergy}");
                GUILayout.Label($"{Local("스태미나", "Stamina")} {state.Stamina:0.#}/{state.StaminaCapacity:0.#}   {Local("이동", "Move stat")} {state.Move:0.##}");
                var design = state.Design;
                if (design != null)
                {
                    var confirmed = design.ApprovedStats;
                    var suggested = design.SuggestedStats;
                    GUILayout.Label($"{Local("확정 기본값", "Approved base")}: {Stats(confirmed)}");
                    GUILayout.Label($"{Local("추천 기본값", "Suggested base")}: {Stats(suggested)}");
                    GUILayout.Label(Local("기본 장비 미정 · 개발 모드", "Starting gear pending · development mode"));
                }
                GUILayout.Label($"{Local("레벨", "Level")} {state.Progression.Level}   AP {state.Progression.AttributePoints}   SP {state.Progression.SkillPoints}");
                GUI.enabled = roster.Started;
                if (GUILayout.Button(Local("개발용 XP +100", "Add 100 development XP"))) state.Progression.AwardExperience(100);
                foreach (var attribute in new[] { GrowthAttribute.Health, GrowthAttribute.Energy, GrowthAttribute.Mobility })
                {
                    GUI.enabled = roster.Started && state.SupportsAttribute(attribute);
                    if (GUILayout.Button($"AP · {attribute}  {state.Progression.AttributeRank(attribute)}/4"))
                        message = state.Invest(attribute).ToString();
                }
                GUI.enabled = roster.Started;
                foreach (var slot in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training })
                {
                    var info = design?.Skill(slot);
                    string slotLabel = slot == GrowthSkill.Training ? "B" : slot.ToString();
                    string label = info == null ? slotLabel : korean ? info.Value.Korean : info.Value.Id;
                    var preview = state.SkillPreview(slot);
                    string detail = preview.HasValue ? PreviewText(preview.Value) : "";
                    if (GUILayout.Button(new GUIContent($"{slotLabel} · {label}  {state.Progression.SkillRank(slot)}/4",
                        Local("SP 투자 전용. 스킬 발동은 비활성입니다.", "SP investment only. Skill activation is disabled.") + detail)))
                        message = state.Invest(slot).ToString();
                }
                GUI.enabled = true;
                GUILayout.Label(Local("인벤토리", "Inventory") + $" ({state.Inventory.TotalSlots})");
                for (int i = 0; i < state.Inventory.TotalSlots; i++)
                {
                    var item = state.Inventory.At(i);
                    GUILayout.Label(item == null ? $"{i + 1}. {Local("비어 있음", "Empty")}" :
                        $"{i + 1}. {item.Definition.Id}  ×{state.Inventory.Quantity(i)}");
                }
                if (!string.IsNullOrEmpty(GUI.tooltip)) GUILayout.Label(GUI.tooltip);
            }
            GUILayout.EndScrollView();
        }

        private static string PreviewText(SkillRankData data)
        {
            string text = $"\nMP {data.Energy} · CD {data.Cooldown:0.##}s";
            if (data.Range > 0) text += $" · {data.Range:0.##}m";
            if (data.AreaRadius > 0) text += $" · r {data.AreaRadius:0.##}m";
            return text;
        }

        private static string Stats((int? Health, int? Energy, float? Move) values) =>
            $"HP {values.Health?.ToString() ?? "—"} / MP {values.Energy?.ToString() ?? "—"} / {values.Move?.ToString("0.##") ?? "—"}";

        private void Show(FormationIssue issue) => message = issue == FormationIssue.None ? null : issue.ToString();
        private string Local(string ko, string en) => korean ? ko : en;

        private void OnDestroy()
        {
            if (skin != null) Destroy(skin);
        }
    }
}
