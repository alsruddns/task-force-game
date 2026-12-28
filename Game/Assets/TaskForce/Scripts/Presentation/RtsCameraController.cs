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

        private UnitCommand displaySource;
        private CameraSceneOptions Options => displaySource != null ? displaySource.Display.CameraScene : CameraSceneOptions.Defaults;
        internal void BindDisplay(UnitCommand source) => displaySource = source;

        private float targetPitch;
        private float targetZoom;
        private RtsPrototypeSettings.CameraConfiguration Configuration => settings.CameraSettings;

        private void Awake()
        {
            Configuration.Validate();
            ResetCamera();
        }

        public void ResetCamera()
        {
            Focus = ClampFocus(Configuration.initialFocus);
            Pitch = targetPitch = Configuration.pitch;
            targetZoom = Configuration.initialZoom;
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = targetZoom;
            ApplyPose();
        }

        internal void FocusMapPoint(Vector3 point)
        {
            Focus = ClampFocus(new Vector2(point.x, point.z));
            ApplyPose();
        }

        internal MatchCameraPose CaptureMatchPose() => new() { focus = Focus, pitch = Pitch, zoom = ZoomSize };

        internal void RestoreMatchPose(MatchCameraPose pose)
        {
            if (!pose.Usable)
            {
                ResetCamera();
                return;
            }

            Focus = ClampFocus(pose.focus);
            Pitch = targetPitch = Mathf.Clamp(pose.pitch, Configuration.minPitch, Configuration.maxPitch);
            targetZoom = Mathf.Clamp(pose.zoom, Configuration.minZoom, Configuration.maxZoom);
            viewCamera.orthographicSize = targetZoom;
            ApplyPose();
        }

        public void Pan(Vector2 input, float deltaTime)
        {
            if (input.sqrMagnitude <= 0f || deltaTime <= 0f)
                return;

            input = Vector2.ClampMagnitude(input, 1f);
            Quaternion yaw = Quaternion.Euler(0f, Configuration.yaw, 0f);
            Vector3 direction = yaw * new Vector3(input.x, 0f, input.y);
            Focus = ClampFocus(Focus + new Vector2(direction.x, direction.z) * (Configuration.panSpeed * Options.PanMultiplier * deltaTime));
            ApplyPose();
        }

        public void Tilt(float wheelDelta)
        {
            if (Mathf.Approximately(wheelDelta, 0f)) return;
            targetPitch = Mathf.Clamp(targetPitch + Mathf.Sign(wheelDelta) * Configuration.tiltStep * Options.TiltMultiplier,
                Configuration.minPitch, Configuration.maxPitch);
        }

        public void Zoom(int direction)
        {
            targetZoom = Mathf.Clamp(targetZoom - direction * Configuration.zoomStep * Options.ZoomMultiplier,
                Configuration.minZoom, Configuration.maxZoom);
        }

        private void LateUpdate() => StepPose(Time.unscaledDeltaTime);

        internal void StepPose(float deltaTime)
        {
            var options = Options;
            if (Pitch != targetPitch)
            {
                Pitch = Mathf.MoveTowards(Pitch, targetPitch, Configuration.tiltSpeed * options.TiltMultiplier * deltaTime);
                ApplyPose();
            }

            if (ZoomSize != targetZoom)
                viewCamera.orthographicSize = Mathf.MoveTowards(ZoomSize, targetZoom, Configuration.zoomSpeed * options.ZoomMultiplier * deltaTime);
        }

        private Vector2 ClampFocus(Vector2 value)
        {
            return new Vector2(
                Mathf.Clamp(value.x, Configuration.minFocus.x, Configuration.maxFocus.x),
                Mathf.Clamp(value.y, Configuration.minFocus.y, Configuration.maxFocus.y));
        }

        private void ApplyPose()
        {
            Quaternion rotation = Quaternion.Euler(0f, Configuration.yaw, 0f) *
                Quaternion.AngleAxis(Pitch, Vector3.right);
            Vector3 target = new(Focus.x, 0f, Focus.y);
            viewCamera.transform.SetPositionAndRotation(
                target - rotation * Vector3.forward * Configuration.distance, rotation);
        }
    }
}
