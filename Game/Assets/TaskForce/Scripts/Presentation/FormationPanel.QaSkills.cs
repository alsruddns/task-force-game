using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool qaSkillsOpen;
        private int qaSkillRoleIndex;

        private void OpenQaSkills()
        {
            if (!command.QaRolePreview || SaveMenuOpen || settings.roles.Length == 0) return;
            qaSkillsOpen = true;
            DrawQaSkills();
        }

        private void DrawQaSkills()
        {
            StartSavePage("QaSkillsTitle");
            Label(saveCard, UiText.Get("QaSkillsScope"), 24, 61, 630, 24, 14);
            for (int index = 0; index < settings.roles.Length; index++)
            {
                int selected = index;
                var role = settings.roles[index];
                float left = 24 + index % 3 * 212;
                float top = 91 + index / 3 * 34;
                var button = SaveButton(saveCard, "QA Skill Role " + role.id, "QaSkillsTitle", left, top, 202, () =>
                {
                    qaSkillRoleIndex = selected;
                    DrawQaSkills();
                });
                button.GetComponentInChildren<Text>().text = UiText.Role(role.id, role.label);
                button.interactable = index != qaSkillRoleIndex;
            }

            var roleId = settings.roles[qaSkillRoleIndex].id;
            var growth = MatchGrowthPolicy.Read(command.MinimapLayout);
            Label(saveCard, UiText.Get("QaSkillsClassSlots"), 24, 200, 304, 23, 16);
            Label(saveCard, UiText.Get("QaSkillsTrainingSlots"), 350, 200, 304, 23, 16);
            for (var slot = GrowthSkill.Q; slot <= GrowthSkill.R; slot++)
            {
                DrawSlot(slot, auxiliary: false, left: 24);
                if (slot != GrowthSkill.R) DrawSlot(slot, auxiliary: true, left: 350);
            }

            Label(saveCard, UiText.Get("QaSkillsUseNote"), 24, 421, 630, 27, 12);
            SaveButton(saveCard, "Close QA Skills", "SaveBack", 24, 451, 132, CloseSaveMenu);

            void DrawSlot(GrowthSkill slot, bool auxiliary, float left)
            {
                var skill = SkillCatalog.Resolve(roleId, slot, auxiliary);
                string status = UiText.Get(QaSkillStatusKey(skill));
                string text = skill == null ? UiText.Get("QaSkillsEmptyRow", slot, status) :
                    UiText.Get("QaSkillsBoundRow", slot, UiText.Get(skill.LabelKey), status);
                if (skill?.Implemented == true)
                {
                    string investment = skill.Investment == GrowthSkill.Training ? UiText.Get("PlanTraining") : skill.Investment.ToString();
                    int level = growth.RequiredLevel(skill.Investment, skill.RequiredRank - 1);
                    string gate = level > 1 ? UiText.Get("QaSkillsLevelGate", investment, skill.RequiredRank, level) :
                        UiText.Get("QaSkillsRankGate", investment, skill.RequiredRank);
                    text += "\n" + gate + " · " + UiText.Get(skill.Passive ? "SkillPassive" : "QaSkillsActive");
                }
                var row = Label(saveCard, text, left, 226 + (int)slot * 47, 304, 44, 14);
                row.name = (auxiliary ? "QA Training Skill " : "QA Class Skill ") + slot;
                row.resizeTextForBestFit = true;
                row.resizeTextMinSize = 11;
                row.resizeTextMaxSize = 14;
            }
        }

        internal static string QaSkillStatusKey(SkillDefinition definition) =>
            definition == null ? "QaSkillsEmpty" : definition.Implemented ? "QaSkillsLinked" : "QaSkillsDisabled";
    }
}
