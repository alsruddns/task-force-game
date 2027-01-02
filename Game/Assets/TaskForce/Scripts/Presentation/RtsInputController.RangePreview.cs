using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class RtsInputController
    {
        private SquadUnit rangePreviewSource;

        internal void ClearRangePreview() => rangePreviewSource = null;

        internal void BeginSelectionMode()
        {
            CancelGesture();
            targeting = true;
            if (cameraHud?.SkillInvestmentOpen != true) rangePreviewSource = command.ActiveSkillUnit;
        }

        internal (Vector3 Origin, float Distance, float Radius, float Width, bool IsSelection)? ReadRangePreview()
        {
            var unit = rangePreviewSource;
            if (unit == null || unit != command.ActiveSkillUnit || !command.IsMapPreview ||
                !command.AcceptsWorldInput || command.SandboxMember != null || Time.timeScale <= 0 ||
                cameraHud?.SkillInvestmentOpen == true || cameraHud?.AttributeInvestmentOpen == true ||
                cameraHud?.LiveGrowthPlanOpen == true ||
                cameraHud?.MapNotesOpen == true || command.GetComponent<FormationPanel>()?.BlocksWorldInput == true ||
                !unit.TryGetComponent<Combatant>(out var actor)) return null;

            Vector3 origin = unit.transform.position;
            if (command.FloorRules is { } floors && floors.FloorAt(origin) > floors.DisplayedFloor) return null;
            if (targeting) return actor.AttackRange > 0 ? (origin, actor.AttackRange, 0f, 0f, true) : null;
            if (aimedSkill == null || skillSource != unit || aimedSkill.Passive ||
                aimedSkill.Target == SkillTargetKind.Self ||
                !aimedSkill.TryRank(unit.Progression, out var rank)) return null;

            float distance = aimedSkill == ClassSkills.SniperFocusedStatus || aimedSkill == ClassSkills.RifleFocusPreview
                ? actor.AttackRange
                : aimedSkill.Target == SkillTargetKind.Placement ? 0 : rank.Range;
            float width = aimedSkill == ClassSkills.RiotBreakthrough ? ClassSkills.RiotBreakthroughWidth : rank.AreaWidth;
            return distance > 0 || rank.AreaRadius > 0 || width > 0
                ? (origin, distance, rank.AreaRadius, width, false) : null;
        }

        internal Vector3? ReadSkillEffectCenter(Vector3 point)
        {
            if (ReadRangePreview() is not { Radius: > 0 } || aimedSkill == null ||
                !CheckpointNumber.Vector(point) || command.MinimapLayout?.Bounds.Contains(MapRoute.Flat(point)) != true)
                return null;
            if (aimedSkill.Target != SkillTargetKind.Placement) return point;

            var actor = skillSource.GetComponent<Combatant>();
            var target = new SkillTarget(point, yaw: placementYaw);
            if (!actor.CanTargetFacilitySkill(aimedSkill, target, Time.timeAsDouble) ||
                !aimedSkill.TryRank(skillSource.Progression, out var rank) ||
                aimedSkill.HasBenefit?.Invoke(actor, target, rank) == false) return null;
            return point;
        }

        internal Vector3[] ReadAreaSequencePreview(Vector3 point)
        {
            if (!ClassSkills.IsIndependentAreaSequence(aimedSkill?.Id) || ReadRangePreview() == null ||
                skillSource == null || !skillSource.TryGetComponent<Combatant>(out var actor) ||
                !aimedSkill.TryRank(skillSource.Progression, out var rank)) return null;

            bool valid = aimedSkill.Id == ClassSkills.RadioAreaSequenceId
                ? actor.TryPlanRadioAreaSequence(point, rank, out var centers, out _)
                : actor.TryPlanGrenadierSequence(point, rank, out centers, out _);
            return valid ? centers : null;
        }

        private void DrawSkillRangePreview()
        {
            if (ReadRangePreview() is not { } preview) return;
            var camera = cameraController.ViewCamera;
            Color previous = GUI.color;
            if (preview.Distance > 0)
            {
                GUI.color = RangeCueColor(effect: false);
                DrawRangeRing(camera, preview.Origin, preview.Distance, dashed: false, outlined: command.Display.UsesColorVisionCues);
                DrawRangeLabel(camera, preview.Origin, -30, preview.IsSelection ? "RangePreviewSelection" :
                    aimedSkill == ClassSkills.RiotBreakthrough ? "RangePreviewTravel" : "RangePreviewSkill", preview.Distance);
            }

            if ((preview.Radius > 0 || preview.Width > 0) && pointer != null)
            {
                Vector2 position = pointer.ReadValue<Vector2>();
                if (!IsOverUi(position) && TryPickGround(position, out var point))
                {
                    GUI.color = RangeCueColor(effect: true);
                    if (ReadSkillEffectCenter(point) is Vector3 centerPoint)
                    {
                        if (ClassSkills.IsIndependentAreaSequence(aimedSkill?.Id))
                        {
                            if (ReadAreaSequencePreview(point) is { } centers)
                                foreach (var center in centers)
                                    DrawRangeRing(camera, center, preview.Radius, dashed: true, outlined: command.Display.UsesColorVisionCues);
                        }
                        else DrawRangeRing(camera, centerPoint, preview.Radius, dashed: true, outlined: command.Display.UsesColorVisionCues);
                        DrawRangeLabel(camera, centerPoint, 8, "RangePreviewRadius", preview.Radius);
                    }
                    if (preview.Width > 0)
                        DrawRangeCorridor(camera, preview.Origin, point, preview.Distance, preview.Width);
                }
            }
            GUI.color = previous;
        }

        private bool SupportsInventoryRangePreview => command.AcceptsWorldInput && Time.timeScale > 0 &&
            cameraHud?.SkillInvestmentOpen != true && cameraHud?.AttributeInvestmentOpen != true &&
            cameraHud?.LiveGrowthPlanOpen != true &&
            cameraHud?.MapNotesOpen != true && command.GetComponent<FormationPanel>()?.BlocksWorldInput != true;

        internal WorldRangePreview? ReadManualAidRangePreview()
        {
            if (!AimingManualAid || itemSource == null || rangePreviewSource != itemSource ||
                !SupportsInventoryRangePreview || !command.TryGetInvestmentTarget(itemSource, out _) ||
                !command.CanAimManualAid(itemSource, itemSlot, aimedItem)) return null;

            Vector3 origin = itemSource.transform.position;
            if (command.FloorRules is { } floors && floors.FloorAt(origin) > floors.DisplayedFloor) return null;
            return new WorldRangePreview(origin, UnitCommand.ManualAidRange, null, 0, "RangePreviewAidPreparation");
        }

        internal WorldRangePreview? ReadSupportInstallationRangePreview(Vector3? cursor = null)
        {
            var definition = aimedItem?.Definition;
            bool smoke = definition?.Effect == ItemEffect.SmokeArea;
            bool light = definition?.Effect is ItemEffect.Flare or ItemEffect.FlareTool;
            float radius = smoke || light ? definition.Magnitude :
                WorldRangePreview.SupportInstallationRadius(command.MinimapLayout, definition?.Installation);
            if (radius <= 0 || itemSource == null || rangePreviewSource != itemSource ||
                !SupportsInventoryRangePreview || !command.TryGetInvestmentTarget(itemSource, out var actor) || !actor.CanUseSkill ||
                itemSource.Inventory.IsUsing || itemSource.Inventory.At(itemSlot) != aimedItem)
                return null;

            Vector3 origin = itemSource.transform.position;
            if (command.FloorRules is { } floors && floors.FloorAt(origin) > floors.DisplayedFloor) return null;

            var encounter = command.ActiveEncounter;
            Vector3? center = cursor is Vector3 point && (definition.Effect switch
            {
                ItemEffect.SmokeArea => encounter.CanPlaceInventorySmoke(actor, point, definition, out _),
                ItemEffect.Flare or ItemEffect.FlareTool => encounter.CanPlaceInventoryLight(origin, point, definition),
                _ => encounter.CanTargetInstallation(actor, point, definition.Installation, placementYaw, Time.timeAsDouble)
            }) ? point : null;
            float distance = light ? Encounter.InventoryLightRange : smoke ? definition.PointRange : 0;
            return new WorldRangePreview(origin, distance, center, radius,
                effectLabel: definition.Installation == InstallationKind.SupplyStorage
                    ? "RangePreviewInteraction" : "RangePreviewRadius");
        }

        private void DrawSupportItemRangePreview()
        {
            var camera = cameraController.ViewCamera;
            if (camera == null || (ReadManualAidRangePreview() ?? ReadSupportInstallationRangePreview()) is not { } preview) return;
            if (preview.Radius > 0 && pointer != null)
            {
                Vector2 screen = pointer.ReadValue<Vector2>();
                if (!IsOverUi(screen) && TryPickGround(screen, out var point))
                    preview = ReadSupportInstallationRangePreview(point) ?? preview;
            }
            DrawWorldRangePreview(camera, preview);
        }

        private void DrawDevelopmentRangePreview()
        {
            var camera = cameraController.ViewCamera;
            if (camera == null || command.ReadDevelopmentRangePreview() is not { } preview) return;
            if (preview.Radius > 0 && !preview.EffectCenter.HasValue && pointer != null)
            {
                Vector2 screen = pointer.ReadValue<Vector2>();
                if (!command.DevelopmentPointerOverPanel(screen) && TryPickGround(screen, out var point))
                    preview = command.ReadDevelopmentRangePreview(point) ?? preview;
            }
            DrawWorldRangePreview(camera, preview);
        }

        private Color RangeCueColor(bool effect)
        {
            var mode = command.Display.ColorVision;
            if (mode == ColorVisionMode.Off)
                return effect ? new Color(1, .88f, .53f, .8f) : new Color(.62f, .92f, 1, .8f);
            var palette = ColorVisionPalette.For(mode);
            var cue = effect ? palette.Effect : palette.Range;
            cue.a = .9f;
            return cue;
        }

        private void DrawWorldRangePreview(Camera camera, WorldRangePreview preview)
        {
            Color previous = GUI.color;
            if (preview.Distance > 0)
            {
                GUI.color = RangeCueColor(effect: false);
                DrawRangeRing(camera, preview.Origin, preview.Distance, dashed: false, outlined: command.Display.UsesColorVisionCues);
                DrawRangeLabel(camera, preview.Origin, -30, preview.DistanceLabel, preview.Distance);
            }
            if (preview.EffectCenter is Vector3 center && preview.Radius > 0)
            {
                GUI.color = RangeCueColor(effect: true);
                DrawRangeRing(camera, center, preview.Radius, dashed: true, outlined: command.Display.UsesColorVisionCues);
                DrawRangeLabel(camera, center, 8, preview.EffectLabel, preview.Radius);
            }
            GUI.color = previous;
        }

        internal static void DrawRangeRing(Camera camera, Vector3 center, float radius, bool dashed, bool outlined = false)
        {
            const int segments = 64;
            center.y += .08f;
            var previous = center + Vector3.right * radius;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (2 * Mathf.PI / segments);
                var next = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                if (!dashed || i % 2 != 0) DrawRangeSegment(camera, previous, next, outlined);
                previous = next;
            }
        }

        private void DrawRangeCorridor(Camera camera, Vector3 origin, Vector3 cursor, float length, float width)
        {
            origin.y += .08f;
            if (!TryRangeCorridor(origin, cursor, length, width, out var end, out var side)) return;
            const int segments = 16;
            for (int i = 0; i < segments; i += 2)
            {
                var from = Vector3.Lerp(origin, end, i / (float)segments);
                var to = Vector3.Lerp(origin, end, (i + 1) / (float)segments);
                DrawRangeSegment(camera, from + side, to + side, command.Display.UsesColorVisionCues);
                DrawRangeSegment(camera, from - side, to - side, command.Display.UsesColorVisionCues);
            }
            DrawRangeSegment(camera, end - side, end + side, command.Display.UsesColorVisionCues);
            DrawRangeLabel(camera, Vector3.Lerp(origin, end, .5f), 8, "RangePreviewWidth", width);
        }

        internal static bool TryRangeCorridor(Vector3 origin, Vector3 cursor, float length, float width,
            out Vector3 end, out Vector3 side) =>
            MapRoute.TryAreaCorridor(origin, cursor, length, width, out end, out side);

        private static void DrawRangeSegment(Camera camera, Vector3 from, Vector3 to, bool outlined)
        {
            Vector3 start = camera.WorldToScreenPoint(from);
            Vector3 end = camera.WorldToScreenPoint(to);
            if (start.z < camera.nearClipPlane || end.z < camera.nearClipPlane) return;
            var a = new Vector2(start.x, Screen.height - start.y);
            var b = new Vector2(end.x, Screen.height - end.y);
            var delta = b - a;
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
            if (outlined)
            {
                Color tint = GUI.color;
                GUI.color = ColorVisionPalette.Outline;
                GUI.DrawTexture(new Rect(a.x - 1, a.y - 2, delta.magnitude + 2, 4), Texture2D.whiteTexture);
                GUI.color = tint;
            }
            GUI.DrawTexture(new Rect(a.x, a.y - 1, delta.magnitude, 2), Texture2D.whiteTexture);
            GUI.matrix = previous;
        }

        private static void DrawRangeLabel(Camera camera, Vector3 origin, float offsetY, string key, float value)
        {
            Vector3 screen = camera.WorldToScreenPoint(origin);
            if (screen.z < camera.nearClipPlane || !camera.pixelRect.Contains(new Vector2(screen.x, screen.y))) return;
            var rect = new Rect(screen.x + 8, Screen.height - screen.y + offsetY, 158, 23);
            Color previous = GUI.color;
            GUI.color = new Color(.07f, .10f, .14f, .95f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
            rect.x += 5;
            UiText.DrawMarker(rect, key, value);
        }
    }
}
