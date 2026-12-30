using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController
    {
        private (System.Guid Token, Encounter Encounter, SquadUnit Source, SupplyCrate Crate, int Revision)? groundSupplySelection;

        internal event System.Action<System.Guid, SquadUnit, System.Guid> GroundSupplyEffectRequested;

        internal SupplyCrate SelectedGroundSupply => groundSupplySelection is { } selected &&
            selected.Encounter == command.ActiveEncounter && selected.Source == command.ActiveSkillUnit &&
            selected.Crate.Revision == selected.Revision && !selected.Crate.IsEmpty ? selected.Crate : null;

        internal System.Guid? SelectGroundSupplyEffectTarget(Vector2 position)
        {
            groundSupplySelection = null;
            var encounter = command.ActiveEncounter;
            var source = command.ActiveSkillUnit;
            if (!command.AcceptsWorldInput || Time.timeScale <= 0 || IsOverUi(position) ||
                encounter?.CoreMatch != true || source == null) return null;
            var supply = encounter.PickSupply(cameraController.ViewCamera, position);
            if (supply == null || supply.IsEmpty || encounter.SupplyVisibility(supply) != SupplyMarkerVisibility.Normal)
                return null;

            var token = System.Guid.NewGuid();
            groundSupplySelection = (token, encounter, source, supply, supply.Revision);
            GroundSupplyEffectRequested?.Invoke(token, source, supply.EntityId);
            return token;
        }

        private void ClearGroundSupplySelection() => groundSupplySelection = null;

        internal bool ResolveGroundSupplyEffect(System.Guid token, double resolvedDamage)
        {
            if (groundSupplySelection is not { } selected || selected.Token != token) return false;
            bool valid = command.AcceptsWorldInput && Time.timeScale > 0 && SelectedGroundSupply != null;
            groundSupplySelection = null;
            return valid && selected.Encounter.NotifyDirectGroundSupplyDamage(selected.Source, selected.Crate.EntityId, resolvedDamage);
        }

        private SkillDefinition aimedSkill;
        private SquadUnit skillSource;
        private bool appendSkill;
        internal bool HasManualAimFor(SquadUnit unit) => skillSource == unit || itemSource == unit ||
            (targeting && unit.IsSelected);
        internal bool AimingSkill => aimedSkill != null;
        internal bool AimingSupport => aimedSkill?.Target == SkillTargetKind.Support;
        internal SkillResult SkillInputResult { get; private set; }

        internal void PressSkill(GrowthSkill slot, bool append)
        {
            var source = command.ActiveSkillUnit;
            var definition = command.ActiveDefinition(slot);
            bool selfCast = aimedSkill != null && aimedSkill == definition && definition.Target == SkillTargetKind.Support && skillSource == source;
            bool wasAppending = selfCast && appendSkill;
            CancelGesture();
            EventSystem.current?.SetSelectedGameObject(null);
            if (command.AuxiliarySkills && slot == GrowthSkill.R)
            {
                RequestMagazineAction(MagazineAction.Reload);
                return;
            }
            if (definition?.Implemented == true && !definition.Passive &&
                source != null && source.GetComponent<Combatant>().ActiveSkillSuppressed)
            {
                SkillInputResult = SkillResult.Silenced;
                return;
            }
            if (definition?.Implemented != true || definition.Target == SkillTargetKind.Self || selfCast || source == null ||
                source.SkillOrders.Read(definition, Time.timeAsDouble).Status == SkillResult.Locked)
            {
                SkillInputResult = command.UseSkill(source, definition, default, append || wasAppending);
                return;
            }
            skillSource = source;
            aimedSkill = definition;
            appendSkill = append;
        }

        internal void RequestMagazineAction(MagazineAction action)
        {
            CancelGesture();
            EventSystem.current?.SetSelectedGameObject(null);
            if (!command.RequestMagazineAction(action)) SkillInputResult = SkillResult.NoBenefit;
            else SkillInputResult = command.ActiveSkillUnit.GetComponent<Combatant>().CurrentMagazineAction == MagazineAction.None
                ? SkillResult.Applied : SkillResult.Preparing;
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
            if (Pressed(keys, ShortcutAction.CycleUnit))
            {
                CancelGesture();
                command.CycleActiveSkillUnit();
                return;
            }
            if (AimingInstallation && keys.rKey.wasPressedThisFrame)
            {
                placementYaw = (placementYaw + 45) % 360;
                return;
            }
            if (keys.bKey.wasPressedThisFrame) ToggleSkillPanel();
            if (keys.qKey.wasPressedThisFrame) PressSkill(GrowthSkill.Q, shift.IsPressed());
            else if (keys.wKey.wasPressedThisFrame) PressSkill(GrowthSkill.W, shift.IsPressed());
            else if (keys.eKey.wasPressedThisFrame) PressSkill(GrowthSkill.E, shift.IsPressed());
            else if (keys.rKey.wasPressedThisFrame) PressSkill(GrowthSkill.R, shift.IsPressed());
            else if (command.AuxiliarySkills && keys.xKey.wasPressedThisFrame) RequestMagazineAction(MagazineAction.Repair);
        }

        internal SkillResult SubmitAimedSkill(SkillTarget target, bool append = false)
        {
            if (aimedSkill == null) return SkillResult.InvalidTarget;
            if (aimedSkill.Id == ClassSkills.RadioSupplyId)
            {
                var right = cameraController.ViewCamera.transform.right;
                float yaw = Mathf.Atan2(-right.z, right.x) * Mathf.Rad2Deg;
                target = new SkillTarget(target.Point, yaw: yaw);
            }
            SkillInputResult = command.UseSkill(skillSource, aimedSkill, target, appendSkill || append);
            CancelGesture();
            return SkillInputResult;
        }

        private void ConfirmAimedSkill(Vector2 position)
        {
            Combatant ally = null;
            InstalledStructure structure = null;
            Vector3 point = default;
            bool found;
            if (aimedSkill.Target == SkillTargetKind.Corpse)
            {
                ally = command.ActiveEncounter.PickCorpse(cameraController.ViewCamera, position);
                found = ally != null;
            }
            else if (aimedSkill.Target == SkillTargetKind.Installation)
            {
                structure = PickInstallation(position);
                found = structure != null;
            }
            else if (aimedSkill.Target is SkillTargetKind.Ally or SkillTargetKind.Support)
            {
                var unit = PickUnit(position);
                found = unit != null && unit.TryGetComponent(out ally);
            }
            else found = TryPickGround(position, out point);
            if (found) SubmitAimedSkill(new SkillTarget(point, ally, placementYaw, structure), shift.IsPressed());
            else
            {
                SkillInputResult = SkillResult.InvalidTarget;
                CancelGesture();
            }
        }
    }
}
