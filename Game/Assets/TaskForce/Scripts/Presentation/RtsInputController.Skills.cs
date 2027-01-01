using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController
    {
        internal SupplyCrate SelectedGroundSupply => command.ActiveSkillUnit?.SkillOrders?.GroundSupplyBeingCleared;

        internal bool SelectGroundSupplyEffectTarget(Vector2 position)
        {
            var encounter = command.ActiveEncounter;
            if (!command.AcceptsWorldInput || Time.timeScale <= 0 || IsOverUi(position) ||
                encounter?.CoreMatch != true) return false;

            var supply = encounter.PickSupply(cameraController.ViewCamera, position);
            if (supply == null || supply.IsEmpty || encounter.SupplyVisibility(supply) != SupplyMarkerVisibility.Normal)
                return false;

            command.QueueGroundSupplyClear(supply, QueueModifierHeld);
            return true;
        }

        private SkillDefinition aimedSkill;
        private SquadUnit skillSource;
        private bool appendSkill;
        internal bool HasManualAimFor(SquadUnit unit) => skillSource == unit || itemSource == unit ||
            (targeting && unit.IsSelected);
        internal bool AimingSkill => aimedSkill != null;
        internal bool ChoosingEngineerCompanion => aimedSkill == ClassSkills.EngineerCompanion &&
            skillSource != null && skillSource == command.ActiveSkillUnit;
        internal bool ChoosingSniperMode => aimedSkill == ClassSkills.SniperModeSelector &&
            skillSource != null && skillSource == command.ActiveSkillUnit;
        internal SkillDefinition DetailsPreviewSkill => aimedSkill?.DetailsOnlyPreview == true ? aimedSkill : null;
        internal bool PreviewingRifleFocus => aimedSkill == ClassSkills.RifleFocusPreview;
        internal bool AimingSupport => aimedSkill?.Target == SkillTargetKind.Support;
        internal SkillResult SkillInputResult { get; private set; }
        private SquadUnit companionFeedbackUnit;
        internal SkillResult? CompanionChoiceResultFor(SquadUnit unit) =>
            companionFeedbackUnit == unit ? SkillInputResult : null;

        internal void PressSkill(GrowthSkill slot, bool append)
        {
            var source = command.ActiveSkillUnit;
            var definition = command.ActiveDefinition(slot);
            companionFeedbackUnit = null;
            bool selfCast = aimedSkill != null && aimedSkill == definition && definition.Target == SkillTargetKind.Support && skillSource == source;
            bool wasAppending = selfCast && appendSkill;
            bool closeCompanionPicker = definition == ClassSkills.EngineerCompanion && ChoosingEngineerCompanion;
            bool closeSniperPicker = definition == ClassSkills.SniperModeSelector && ChoosingSniperMode;
            bool closeDetailsPreview = definition != null && definition == DetailsPreviewSkill;
            CancelGesture();
            EventSystem.current?.SetSelectedGameObject(null);
            if (command.AuxiliarySkills && slot == GrowthSkill.R)
            {
                RequestMagazineAction(MagazineAction.Reload);
                return;
            }
            if (source != null && (definition == ClassSkills.RifleFocusPreview || definition?.DetailsOnlyPreview == true))
            {
                var actor = source.GetComponent<Combatant>();
                if (closeDetailsPreview)
                    SkillInputResult = SkillResult.Cancelled;
                else if (!definition.TryRank(source.Progression, out _))
                    SkillInputResult = SkillResult.Locked;
                else if (!command.AcceptsWorldInput || Time.timeScale <= 0 || !actor.CanUseSkill)
                    SkillInputResult = SkillResult.Blocked;
                else if (actor.ActiveSkillSuppressed)
                    SkillInputResult = SkillResult.Silenced;
                else
                {
                    SkillInputResult = SkillResult.None;
                    aimedSkill = definition;
                    skillSource = source;
                    rangePreviewSource = source;
                }
                return;
            }
            if (definition == ClassSkills.SniperModeSelector && source != null)
            {
                CloseCompanionWorkPanel();
                SkillInputResult = closeSniperPicker ? SkillResult.Cancelled
                    : source.SkillOrders.Read(definition, Time.timeAsDouble).Status;
                if (SkillInputResult == SkillResult.None && command.AcceptsWorldInput && Time.timeScale > 0)
                {
                    aimedSkill = definition;
                    skillSource = source;
                }
                return;
            }
            if (definition == ClassSkills.EngineerCompanion && source != null)
            {
                CloseCompanionWorkPanel();
                companionFeedbackUnit = source;
                SkillInputResult = closeCompanionPicker ? SkillResult.Cancelled
                    : source.SkillOrders.Read(definition, Time.timeAsDouble).Status;
                if (SkillInputResult == SkillResult.None && command.AcceptsWorldInput && Time.timeScale > 0)
                {
                    aimedSkill = definition;
                    skillSource = source;
                }
                return;
            }
            if (source?.SkillOrders?.BlocksNewSkill(definition) == true)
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
            rangePreviewSource = source;
            appendSkill = append;
        }

        internal void ChooseSniperMode(SniperSpecialMode mode)
        {
            if (!ChoosingSniperMode) return;
            SubmitAimedSkill(new SkillTarget(default, specialMode: mode));
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void CancelSniperModeChoice()
        {
            if (!ChoosingSniperMode) return;
            CancelGesture();
            SkillInputResult = SkillResult.Cancelled;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void ChooseEngineerCompanion(EngineerCompanionRole role)
        {
            if (!ChoosingEngineerCompanion) return;
            SubmitAimedSkill(new SkillTarget(default, companionRole: role));
            EventSystem.current?.SetSelectedGameObject(null);
        }

        internal void CancelEngineerCompanionChoice()
        {
            if (!ChoosingEngineerCompanion) return;
            CancelGesture();
            SkillInputResult = SkillResult.Cancelled;
            EventSystem.current?.SetSelectedGameObject(null);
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
            if (!command.IsMapPreview || keys == null || focus != null || overUi ||
                cameraHud?.SkillInvestmentOpen == true || cameraHud?.AttributeInvestmentOpen == true) return;
            if (Pressed(keys, ShortcutAction.CycleUnit))
            {
                CancelGesture();
                command.CycleActiveSkillUnit();
                return;
            }
            if (AimingInstallation && Pressed(keys, ShortcutAction.SkillR))
            {
                placementYaw = (placementYaw + 45) % 360;
                return;
            }
            if (Pressed(keys, ShortcutAction.SkillTraining)) ToggleSkillPanel();
            if (Pressed(keys, ShortcutAction.SkillQ)) PressSkill(GrowthSkill.Q, QueueModifierHeld);
            else if (Pressed(keys, ShortcutAction.SkillW)) PressSkill(GrowthSkill.W, QueueModifierHeld);
            else if (Pressed(keys, ShortcutAction.SkillE)) PressSkill(GrowthSkill.E, QueueModifierHeld);
            else if (Pressed(keys, ShortcutAction.SkillR)) PressSkill(GrowthSkill.R, QueueModifierHeld);
            else if (command.AuxiliarySkills && Pressed(keys, ShortcutAction.AuxiliaryRepair)) RequestMagazineAction(MagazineAction.Repair);
        }

        internal SkillResult SubmitAimedSkill(SkillTarget target, bool append = false)
        {
            if (aimedSkill == null || (aimedSkill == ClassSkills.EngineerCompanion && !ChoosingEngineerCompanion) ||
                (aimedSkill == ClassSkills.SniperModeSelector && !ChoosingSniperMode))
                return SkillResult.InvalidTarget;
            if (DetailsPreviewSkill != null)
            {
                CancelGesture();
                return SkillInputResult = SkillResult.Unsupported;
            }
            if (PreviewingRifleFocus)
            {
                bool valid = skillSource != null && command.ActiveSkillUnit == skillSource &&
                    command.AcceptsWorldInput && Time.timeScale > 0 &&
                    skillSource.TryGetComponent<Combatant>(out var actor) && actor.CanUseSkill && !actor.ActiveSkillSuppressed &&
                    target.Resolve(SkillTargetKind.Monster, actor, out _) &&
                    actor.CanSelectMonsterWithinGameRange(target.Monster);
                CancelGesture();
                return SkillInputResult = valid ? SkillResult.Unsupported : SkillResult.InvalidTarget;
            }
            if (ClassSkills.IsSupplyDelivery(aimedSkill.Id))
            {
                var right = cameraController.ViewCamera.transform.right;
                float yaw = Mathf.Atan2(-right.z, right.x) * Mathf.Rad2Deg;
                target = new SkillTarget(target.Point, yaw: yaw);
            }
            SkillInputResult = command.UseSkill(skillSource, aimedSkill, target, appendSkill || append);
            CancelGesture();
            return SkillInputResult;
        }

        internal void ConfirmAimedSkill(Vector2 position)
        {
            if (DetailsPreviewSkill != null)
            {
                CancelGesture();
                SkillInputResult = SkillResult.Cancelled;
                return;
            }
            if (aimedSkill == ClassSkills.SniperModeSelector)
            {
                CancelSniperModeChoice();
                CancelGesture();
                return;
            }
            if (aimedSkill == ClassSkills.EngineerCompanion)
            {
                CancelEngineerCompanionChoice();
                CancelGesture();
                return;
            }
            Combatant ally = null, monster = null;
            InstalledStructure structure = null;
            Vector3 point = default;
            bool found;
            if (aimedSkill.Target == SkillTargetKind.Corpse)
            {
                ally = command.ActiveEncounter.PickCorpse(cameraController.ViewCamera, position);
                found = ally != null;
            }
            else if (aimedSkill.Target == SkillTargetKind.Monster)
            {
                var camera = cameraController.ViewCamera;
                found = Physics.Raycast(camera.ScreenPointToRay(position), out var hit, camera.farClipPlane,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (found) monster = hit.collider.GetComponentInParent<Combatant>();
                found = skillSource != null && skillSource.TryGetComponent<Combatant>(out var caster) &&
                    caster.IsValidMonsterStatusTarget(monster);
            }
            else if (aimedSkill.Target == SkillTargetKind.Installation)
            {
                structure = PickInstallation(position, includeStaticRepair: aimedSkill == ClassSkills.InstallationRepair);
                found = structure != null;
            }
            else if (aimedSkill.Target is SkillTargetKind.Ally or SkillTargetKind.Support)
            {
                var unit = PickUnit(position);
                found = unit != null && unit.TryGetComponent(out ally);
            }
            else found = TryPickGround(position, out point);
            if (found) SubmitAimedSkill(new SkillTarget(point, ally, placementYaw, structure, monster), QueueModifierHeld);
            else
            {
                SkillInputResult = SkillResult.InvalidTarget;
                CancelGesture();
            }
        }
    }
}
