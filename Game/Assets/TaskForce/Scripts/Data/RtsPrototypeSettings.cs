using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct StaminaPolicy
    {
        internal const float DefaultCapacity = 100f, DefaultDrain = 40f, DefaultRecovery = 25f;

        public float capacity, drainPerSecond, recoveryPerSecond;

        internal bool Valid => Positive(capacity) && Positive(drainPerSecond) && Positive(recoveryPerSecond);
        internal bool IsMissing => capacity == 0 && drainPerSecond == 0 && recoveryPerSecond == 0;
        internal bool CanRestore => Valid || IsMissing;
        internal StaminaPolicy WithFallback(StaminaPolicy fallback) => IsMissing ? fallback : this;

        private static bool Positive(float value) => value > 0f && float.IsFinite(value);
    }

    [CreateAssetMenu(menuName = "Task Force/RTS Prototype Settings")]
    public sealed class RtsPrototypeSettings : ScriptableObject
    {
        [Serializable]
        public sealed class CameraConfiguration
        {
            [Range(5f, 90f)] public float pitch = 60f;
            [Range(5f, 90f)] public float minPitch = 50f;
            [Range(5f, 90f)] public float maxPitch = 90f;
            [Min(0.1f)] public float tiltStep = 5f;
            [Min(0.1f)] public float tiltSpeed = 100f;
            public float yaw = 35f;
            [Min(1f)] public float distance = 48f;
            [Min(0.1f)] public float panSpeed = 15f;
            [Min(0.1f)] public float zoomStep = 2f;
            [Min(1f)] public float minZoom = 10f;
            [Min(1f)] public float maxZoom = 32f;
            [Min(0.1f)] public float zoomSpeed = 28f;
            public float initialZoom = 24f;
            public Vector2 initialFocus = new(0f, -2f);
            public Vector2 minFocus = new(-23f, -19f);
            public Vector2 maxFocus = new(23f, 19f);

            public void Validate()
            {
                if (!(minPitch >= 5f && maxPitch <= 90f && pitch >= minPitch && pitch <= maxPitch) ||
                    !IsPositiveFinite(tiltStep) || !IsPositiveFinite(tiltSpeed) || !IsPositiveFinite(zoomSpeed) ||
                    !IsPositiveFinite(distance) || !IsPositiveFinite(panSpeed) || !IsPositiveFinite(zoomStep) ||
                    !(minZoom > 0f && initialZoom >= minZoom && initialZoom <= maxZoom && float.IsFinite(maxZoom)) ||
                    minFocus.x > maxFocus.x || minFocus.y > maxFocus.y)
                    throw new InvalidOperationException("Invalid RTS camera configuration.");
            }

            private static bool IsPositiveFinite(float value) => value > 0f && float.IsFinite(value);
        }

        [Serializable]
        public sealed class SelectionConfiguration
        {
            [Min(1f)] public float dragThresholdPixels = 8f;
        }

        [Serializable]
        public sealed class MovementConfiguration
        {
            [Min(0.1f)] public float speed = 6f;
            [Min(1f)] public float sprintSpeedMultiplier = 1.5f;
            [Min(1f)] public float sprintCapacity = StaminaPolicy.DefaultCapacity;
            [Min(0.1f)] public float sprintDrainPerSecond = StaminaPolicy.DefaultDrain;
            [Min(0.1f)] public float sprintRecoveryPerSecond = StaminaPolicy.DefaultRecovery;
            [Min(0.1f)] public float angularSpeed = 540f;
            [Min(0.1f)] public float radius = 0.45f;
            [Min(0.1f)] public float height = 1.8f;
            [Min(0.01f)] public float stoppingDistance = 0.15f;
            [Min(0.1f)] public float formationSpacing = 1.8f;
            [Min(0.01f)] public float minimumSeparation = 1.35f;
            [Min(0.01f)] public float sampleRadius = 0.65f;
            [Min(1)] public int extraSearchRings = 3;

            internal StaminaPolicy Stamina => new()
            {
                capacity = sprintCapacity, drainPerSecond = sprintDrainPerSecond, recoveryPerSecond = sprintRecoveryPerSecond
            };

            public void Validate()
            {
                if (speed <= 0f || angularSpeed <= 0f || radius <= 0f || height < radius * 2f ||
                    stoppingDistance < 0f || formationSpacing < minimumSeparation ||
                    minimumSeparation < radius * 2f + stoppingDistance * 2f || sampleRadius <= 0f ||
                    extraSearchRings < 1 || !(sprintSpeedMultiplier >= 1f && float.IsFinite(sprintSpeedMultiplier)) ||
                    !Stamina.Valid)
                    throw new InvalidOperationException("Invalid RTS movement configuration.");
            }

        }

        [SerializeField] private CameraConfiguration cameraSettings = new();
        [SerializeField] private SelectionConfiguration selectionSettings = new();
        [SerializeField] private MovementConfiguration movementSettings = new();

        public bool enableRoaming;
        public bool enableEvacuation;
        public CombatSettings combat = new();
        public FormationSettings formation = new();
        public ProgressionSettings progression = new();
        public VisionSettings vision = new();
        public WaveSettings waveDemo = new();
        public SurvivalSettings survival = new();
        public SupplySettings supplies = new();
        public InfectionSettings infection = new();
        public CameraConfiguration CameraSettings => cameraSettings;
        public SelectionConfiguration SelectionSettings => selectionSettings;
        public MovementConfiguration MovementSettings => movementSettings;
    }
}
