using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private const string ExperienceField = "QA16 training experience";
        private string experienceInput = "";
        private bool experienceFieldFocused;
        internal bool TrainingExperienceFocused => experienceFieldFocused;
        private DevelopmentRosterMember ActiveGrowthMember => Training && !command.DevelopmentTrainingPaused &&
            CurrentSkillMember is { Health: > 0 } member ? member : null;

        private void ResetTrainingExperienceInput()
        {
            experienceInput = "";
            experienceFieldFocused = false;
        }

        internal bool TryGrantTrainingExperience(string input)
        {
            if (ActiveGrowthMember is not { } member || lastSkillCommandFrame == Time.frameCount ||
                !CheckpointNumber.Xp(input?.Trim(), out decimal amount) || amount <= 0) return false;
            var progress = member.Progression;
            decimal total = progress.TotalEarnedExperience;
            if (amount > decimal.MaxValue - total || total + amount <= total) return false;

            lastSkillCommandFrame = Time.frameCount;
            progress.AwardExperience(amount);
            ResetTrainingExperienceInput();
            return true;
        }

        internal InvestmentResult InvestTrainingAttribute(GrowthAttribute attribute, int observedRank)
        {
            if (ActiveGrowthMember is not { } member || lastSkillCommandFrame == Time.frameCount ||
                !member.SupportsAttribute(attribute)) return InvestmentResult.Inactive;
            lastSkillCommandFrame = Time.frameCount;
            return member.Progression.AttributeRank(attribute) == observedRank
                ? member.Invest(attribute) : InvestmentResult.StaleRank;
        }

        private void DrawTrainingExperience(DevelopmentRosterMember member)
        {
            var progress = member.Progression;
            string xp = progress.AtMaximumLevel
                ? Local($"레벨 상한 · 초과 XP {CheckpointNumber.Xp(progress.PostCapExperience)}",
                    $"Level cap · post-cap XP {CheckpointNumber.Xp(progress.PostCapExperience)}")
                : $"XP {CheckpointNumber.Xp(progress.Experience)} / {progress.NextLevelExperience}";
            GUILayout.Label(xp);
            if (ActiveGrowthMember != member) return;

            GUILayout.Label(Local("훈련 XP 수동 입력", "Manual training XP"));
            GUI.SetNextControlName(ExperienceField);
            experienceInput = GUILayout.TextField(experienceInput, 30);
            experienceFieldFocused = GUI.GetNameOfFocusedControl() == ExperienceField;
            if (experienceFieldFocused && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                GUI.FocusControl(null);
                experienceFieldFocused = false;
                Event.current.Use();
            }

            if (GUILayout.Button(Local("입력한 XP 부여", "Grant entered XP")))
            {
                if (TryGrantTrainingExperience(experienceInput))
                {
                    GUI.FocusControl(null);
                    message = Local("선택 대원에게 훈련 XP를 부여했습니다.", "Training XP granted to the selected member.");
                }
                else message = Local("양수의 XP 값을 입력하세요.", "Enter a positive XP amount.");
            }
        }
    }
}
