using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private static readonly Injury[] ManualDevelopmentInjuries =
        {
            Injury.Infection, Injury.AdvancedInfection, Injury.Bleeding, Injury.AdvancedBleeding
        };

        private bool showDevelopmentStatuses;

        private void DrawDevelopmentStatuses(DevelopmentRosterMember member, bool eligible)
        {
            if (!member.CanExerciseRecovery) return;
            foreach (var injury in ManualDevelopmentInjuries)
            {
                double remaining = member.DevelopmentInjuryRemaining(injury);
                if (remaining > 0) GUILayout.Label($"{UiText.Get("Injury" + injury)} · {remaining:0.0}s");
            }
            if (member.DevelopmentActionLocked)
                GUILayout.Label($"{Local("행동 제한", "Action lock")} · {member.DevelopmentActionLockRemaining:0.0}s");
            showDevelopmentStatuses = GUILayout.Toggle(showDevelopmentStatuses, Local("훈련 상태 직접 입력", "Manual training statuses"));
            if (!showDevelopmentStatuses) return;

            GUI.enabled = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused && member.Health > 0;
            foreach (var injury in ManualDevelopmentInjuries)
            {
                string label = UiText.Get("Injury" + injury);
                if (GUILayout.Button(label))
                {
                    bool applied = command.ApplyDevelopmentInjury(injury);
                    bool immune = (injury is Injury.Infection or Injury.AdvancedInfection) && member.ImmuneToGameInfection;
                    message = applied ? SkillMessage(SkillResult.Applied) :
                        immune ? Local("게임 감염 상태 면역", "Immune to game infection states") :
                        Local("현재 상태에 적용할 수 없습니다.", "The current status prevents application.");
                }
            }
            if (GUILayout.Button(Local("훈련 행동 제한", "Apply training action lock")))
                message = SkillMessage(command.ApplyDevelopmentActionLock() ? SkillResult.Applied : SkillResult.Blocked);
            GUI.enabled = true;
        }
    }
}
