using UnityEngine;

namespace TaskForce.Rts
{
    public sealed class RtsCameraController : MonoBehaviour
    {
        [SerializeField] private RtsPrototypeSettings settings;
        [SerializeField] private Camera viewCamera;

        public Camera ViewCamera => viewCamera;
        public Vector2 Focus { get; private set; }
        public float ZoomSize => viewCamera.orthographicSize;
        public float Pitch { get; private set; }
        internal float Yaw { get; private set; }

        private UnitCommand displaySource;
        private CameraSceneOptions Options => displaySource != null ? displaySource.Display.CameraScene : CameraSceneOptions.Defaults;
        internal void BindDisplay(UnitCommand source) => displaySource = source;

        private const float LowPitchTransition = 35f;
        private const float LowPitchDistancePerZoom = 1.35f;
        private const float FocusClearance = .65f;
        private int terrainMask, cameraObstacleMask;
        private float targetPitch;
        private float targetZoom;
        internal SquadUnit FollowedUnit { get; private set; }
        private RtsPrototypeSettings.CameraConfiguration Configuration => settings.CameraSettings;

        private void Awake()
        {
            Configuration.Validate();
            terrainMask = LayerMask.GetMask("Ground");
            cameraObstacleMask = terrainMask | LayerMask.GetMask("Obstacle");
            ResetCamera();
        }

        public void ResetCamera()
        {
            FollowedUnit = null;
            Focus = ClampFocus(Configuration.initialFocus);
            ResetViewAngleAndZoom();
        }

        internal void ResetViewAngleAndZoom()
        {
            Pitch = targetPitch = Configuration.pitch;
            Yaw = Configuration.yaw;
            targetZoom = Configuration.initialZoom;
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = targetZoom;
            ApplyPose();
        }

        internal void FocusMapPoint(Vector3 point)
        {
            FollowedUnit = null;
            UpdateFocus(point);
        }

        internal void FocusSelectedUnit(SquadUnit unit)
        {
            if (FollowedUnit != null) FollowedUnit = unit;
            UpdateFocus(unit.transform.position);
        }

        internal void ToggleFollow(SquadUnit unit)
        {
            if (FollowedUnit != null) FollowedUnit = null;
            else if (displaySource?.CanCameraFocusUnit(unit) == true)
            {
                FollowedUnit = unit;
                UpdateFocus(unit.transform.position);
            }
        }

        private void UpdateFocus(Vector3 point)
        {
            Vector2 next = ClampFocus(new Vector2(point.x, point.z));
            if (Focus == next) return;
            Focus = next;
            ApplyPose();
        }

        internal MatchCameraPose CaptureMatchPose() => new() { focus = Focus, pitch = Pitch, zoom = ZoomSize, hasYaw = true, yaw = Yaw };

        internal void RestoreMatchPose(MatchCameraPose pose)
        {
            if (!pose.Usable)
            {
                ResetCamera();
                return;
            }

            Focus = ClampFocus(pose.focus);
            Pitch = targetPitch = Mathf.Clamp(pose.pitch, Configuration.minPitch, Configuration.maxPitch);
            Yaw = pose.hasYaw && float.IsFinite(pose.yaw) ? Mathf.Repeat(pose.yaw, 360f) : Configuration.yaw;
            targetZoom = Mathf.Clamp(pose.zoom, Configuration.minZoom, Configuration.maxZoom);
            viewCamera.orthographicSize = targetZoom;
            ApplyPose();
        }

        public void Pan(Vector2 input, float deltaTime)
        {
            if (input.sqrMagnitude <= 0f || deltaTime <= 0f)
                return;

            FollowedUnit = null;
            input = Vector2.ClampMagnitude(input, 1f);
            Quaternion yaw = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 direction = yaw * new Vector3(input.x, 0f, input.y);
            Focus = ClampFocus(Focus + new Vector2(direction.x, direction.z) * (Configuration.panSpeed * Options.PanMultiplier * deltaTime));
            ApplyPose();
        }

        public void Tilt(float wheelDelta)
        {
            if (Mathf.Approximately(wheelDelta, 0f)) return;
            FollowedUnit = null;
            targetPitch = Mathf.Clamp(targetPitch + Mathf.Sign(wheelDelta) * Configuration.tiltStep * Options.TiltMultiplier,
                Configuration.minPitch, Configuration.maxPitch);
        }

        internal void RotateWithKeys(int pitch, int yaw, float deltaTime)
        {
            if ((pitch == 0 && yaw == 0) || deltaTime <= 0f) return;
            FollowedUnit = null;
            float degrees = Configuration.tiltSpeed * Options.TiltMultiplier * deltaTime;
            targetPitch = Mathf.Clamp(targetPitch + pitch * degrees, Configuration.minPitch, Configuration.maxPitch);
            if (yaw == 0) return;
            Yaw = Mathf.Repeat(Yaw + yaw * degrees, 360f);
            ApplyPose();
        }

        public void Zoom(int direction)
        {
            FollowedUnit = null;
            targetZoom = Mathf.Clamp(targetZoom - direction * Configuration.zoomStep * Options.ZoomMultiplier,
                Configuration.minZoom, Configuration.maxZoom);
        }

        private void LateUpdate()
        {
            if (displaySource?.CanCameraFocusUnit(FollowedUnit) == true)
                UpdateFocus(FollowedUnit.transform.position);
            else FollowedUnit = null;
            StepPose(Time.unscaledDeltaTime);
        }

        internal void StepPose(float deltaTime)
        {
            var options = Options;
            bool tiltMoving = Pitch != targetPitch;
            bool zoomMoving = ZoomSize != targetZoom;
            if (tiltMoving)
                Pitch = Mathf.MoveTowards(Pitch, targetPitch, Configuration.tiltSpeed * options.TiltMultiplier * deltaTime);
            if (zoomMoving)
                viewCamera.orthographicSize = Mathf.MoveTowards(ZoomSize, targetZoom, Configuration.zoomSpeed * options.ZoomMultiplier * deltaTime);
            if (tiltMoving || (zoomMoving && Pitch < LowPitchTransition)) ApplyPose();
        }

        private Vector2 ClampFocus(Vector2 value)
        {
            return new Vector2(
                Mathf.Clamp(value.x, Configuration.minFocus.x, Configuration.maxFocus.x),
                Mathf.Clamp(value.y, Configuration.minFocus.y, Configuration.maxFocus.y));
        }

        private void ApplyPose()
        {
            Quaternion rotation = Quaternion.Euler(0f, Yaw, 0f) *
                Quaternion.AngleAxis(Pitch, Vector3.right);
            Vector3 target = new(Focus.x, 0f, Focus.y);
            if (Pitch >= LowPitchTransition)
            {
                viewCamera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * Configuration.distance, rotation);
                return;
            }

            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LowPitchTransition, Configuration.minPitch, Pitch));
            float distance = Mathf.Lerp(Configuration.distance,
                Mathf.Min(Configuration.distance, ZoomSize * LowPitchDistancePerZoom), blend);
            float clearance = Mathf.Max(viewCamera.nearClipPlane, .3f);
            float surface = SurfaceHeight(target, terrainMask);
            target.y = Mathf.Lerp(0f, surface + FocusClearance, blend);
            Vector3 towardsEye = -(rotation * Vector3.forward);
            Vector3 probe = target;
            probe.y = Mathf.Max(probe.y, surface + clearance);
            if (Physics.SphereCast(probe, clearance, towardsEye, out var hit, distance,
                    cameraObstacleMask, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, hit.distance - .05f);

            Vector3 eye = target + towardsEye * distance;
            eye.y = Mathf.Max(eye.y, SurfaceHeight(eye, cameraObstacleMask) + clearance);
            if ((eye - target).sqrMagnitude < FocusClearance * FocusClearance)
                eye.y = target.y + FocusClearance;
            viewCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, rotation * Vector3.up));
        }

        private float SurfaceHeight(Vector3 point, int layers)
        {
            float range = Configuration.distance * 2f;
            var origin = new Vector3(point.x, Configuration.distance, point.z);
            return Physics.Raycast(origin, Vector3.down, out var surface, range, layers, QueryTriggerInteraction.Ignore)
                ? surface.point.y : 0f;
        }
    }
}
