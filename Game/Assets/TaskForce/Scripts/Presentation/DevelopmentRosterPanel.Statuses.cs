using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private static readonly Injury[] ManualDevelopmentInjuries =
        {
            Injury.Infection, Injury.AdvancedInfection, Injury.Bleeding, Injury.AdvancedBleeding
        };

        private static readonly Injury[] Qa21ManualDevelopmentInjuries =
            ManualDevelopmentInjuries.Append(Injury.Minor).ToArray();

        private bool showDevelopmentStatuses;

        private void DrawDevelopmentSilence(DevelopmentRosterMember member, bool eligible)
        {
            if (member.NewSkillsSuppressed) GUILayout.Label(UiText.Get("SkillSilenced"));
            bool placed = command.TrainingEnvironment?.HasSilenceMarker == true;
            if (placed)
                GUILayout.Label(Local("훈련 봉쇄 지점 · 반경 150m", "Training Silence marker · 150m radius"));
            GUI.enabled = !command.DevelopmentTrainingPaused && !InvestmentOpen && (placed || (eligible && member.Health > 0));
            if (placed)
            {
                if (GUILayout.Button(Local("훈련 봉쇄 지점 해제", "Remove training Silence marker")))
                    command.RemoveDevelopmentSilenceMarker();
            }
            else if (GUILayout.Button(Local("현재 대원 위치에 훈련 봉쇄 지점 배치", "Place training Silence marker at selected member")))
                command.PlaceDevelopmentSilenceMarker();
            GUI.enabled = true;
        }

        private void DrawDevelopmentStatuses(DevelopmentRosterMember member, bool eligible)
        {
            if (!member.SupportsDevelopmentInjuries) return;
            var injuries = member.Design?.Qa21SourceOnly == true ? Qa21ManualDevelopmentInjuries : ManualDevelopmentInjuries;
            foreach (var injury in injuries)
            {
                double remaining = member.DevelopmentInjuryRemaining(injury);
                if (remaining > 0) GUILayout.Label($"{UiText.Get("Injury" + injury)} · {remaining:0.0}s");
            }
            if (member.DevelopmentActionLocked)
                GUILayout.Label($"{Local("행동 제한", "Action lock")} · {member.DevelopmentActionLockRemaining:0.0}s");
            showDevelopmentStatuses = GUILayout.Toggle(showDevelopmentStatuses, Local("훈련 상태 직접 입력", "Manual training statuses"));
            if (!showDevelopmentStatuses) return;

            GUI.enabled = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused && member.Health > 0;
            foreach (var injury in injuries)
            {
                string label = UiText.Get("Injury" + injury);
                if (GUILayout.Button(EffectSlotContent(label, "", InjuryRules.DamageClassification(injury).Type, korean)))
                {
                    bool applied = command.ApplyDevelopmentInjury(injury);
                    bool immune = (injury is Injury.Infection or Injury.AdvancedInfection) && member.ImmuneToGameInfection;
                    message = applied ? SkillMessage(SkillResult.Applied) :
                        immune ? Local("게임 감염 상태 면역", "Immune to game infection states") :
                        Local("현재 상태에 적용할 수 없습니다.", "The current status prevents application.");
                }
            }
            if (member.CanExerciseRecovery && GUILayout.Button(Local("훈련 행동 제한", "Apply training action lock")))
                message = SkillMessage(command.ApplyDevelopmentActionLock() ? SkillResult.Applied : SkillResult.Blocked);
            GUI.enabled = true;
        }
    }
}
