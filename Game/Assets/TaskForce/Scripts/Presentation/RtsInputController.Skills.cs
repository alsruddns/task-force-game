using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController
    {
        private SkillDefinition aimedSkill;
        private SquadUnit skillSource;
        private bool appendSkill;
        internal bool AimingSkill => aimedSkill != null;
        internal SkillResult SkillInputResult { get; private set; }

        internal void PressSkill(GrowthSkill slot, bool append)
        {
            var source = command.ActiveSkillUnit;
            var definition = command.ActiveDefinition(slot);
            CancelGesture();
            EventSystem.current?.SetSelectedGameObject(null);
            if (definition == null || definition.Target == SkillTargetKind.Self)
            {
                SkillInputResult = command.UseSkill(source, definition, default, append);
                return;
            }
            skillSource = source;
            aimedSkill = definition;
            appendSkill = append;
        }

        internal void ToggleSkillPanel()
        {
            CancelGesture();
            EventSystem.current?.SetSelectedGameObject(null);
            command.ToggleAuxiliarySkills();
        }

        private void ReadSkillKeys(Keyboard keys, bool overUi, Selectable focus)
        {
            if (!command.IsMapPreview || keys == null || focus != null || overUi) return;
            if (keys.tabKey.wasPressedThisFrame)
            {
                CancelGesture();
                command.CycleActiveSkillUnit();
                return;
            }
            if (keys.bKey.wasPressedThisFrame) ToggleSkillPanel();
            if (keys.qKey.wasPressedThisFrame) PressSkill(GrowthSkill.Q, shift.IsPressed());
            else if (keys.wKey.wasPressedThisFrame) PressSkill(GrowthSkill.W, shift.IsPressed());
            else if (keys.eKey.wasPressedThisFrame) PressSkill(GrowthSkill.E, shift.IsPressed());
            else if (keys.rKey.wasPressedThisFrame) PressSkill(GrowthSkill.R, shift.IsPressed());
        }

        private void ConfirmAimedSkill(Vector2 position)
        {
            Combatant ally = null;
            Vector3 point = default;
            bool found;
            if (aimedSkill.Target == SkillTargetKind.Ally)
            {
                var unit = PickUnit(position);
                found = unit != null && unit.TryGetComponent(out ally);
            }
            else found = TryPickGround(position, out point);
            SkillInputResult = found ? command.UseSkill(skillSource, aimedSkill, new SkillTarget(point, ally),
                appendSkill || shift.IsPressed()) : SkillResult.InvalidTarget;
            CancelGesture();
        }
    }
}
