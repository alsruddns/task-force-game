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

        private RtsPrototypeSettings.CameraConfiguration Configuration => settings.CameraSettings;

        private void Awake()
        {
            Configuration.Validate();
            ResetCamera();
        }

        public void ResetCamera()
        {
            Focus = ClampFocus(Configuration.initialFocus);
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = Configuration.initialZoom;
            ApplyPose();
        }

        public void Pan(Vector2 input, float deltaTime)
        {
            if (input.sqrMagnitude <= 0f || deltaTime <= 0f)
                return;

            input = Vector2.ClampMagnitude(input, 1f);
            Quaternion yaw = Quaternion.Euler(0f, Configuration.yaw, 0f);
            Vector3 direction = yaw * new Vector3(input.x, 0f, input.y);
            Focus = ClampFocus(Focus + new Vector2(direction.x, direction.z) * (Configuration.panSpeed * deltaTime));
            ApplyPose();
        }

        public void Zoom(float wheelDelta)
        {
            if (Mathf.Approximately(wheelDelta, 0f))
                return;

            viewCamera.orthographicSize = Mathf.Clamp(
                viewCamera.orthographicSize - Mathf.Sign(wheelDelta) * Configuration.zoomStep,
                Configuration.minZoom,
                Configuration.maxZoom);
        }

        private Vector2 ClampFocus(Vector2 value)
        {
            return new Vector2(
                Mathf.Clamp(value.x, Configuration.minFocus.x, Configuration.maxFocus.x),
                Mathf.Clamp(value.y, Configuration.minFocus.y, Configuration.maxFocus.y));
        }

        private void ApplyPose()
        {
            Quaternion rotation = Quaternion.Euler(Configuration.pitch, Configuration.yaw, 0f);
            Vector3 target = new(Focus.x, 0f, Focus.y);
            viewCamera.transform.SetPositionAndRotation(
                target - rotation * Vector3.forward * Configuration.distance, rotation);
        }
    }
}
