using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [CreateAssetMenu(menuName = "Task Force/RTS Prototype Settings")]
    public sealed class RtsPrototypeSettings : ScriptableObject
    {
        [Serializable]
        public sealed class CameraConfiguration
        {
            [Range(15f, 80f)] public float pitch = 55f;
            public float yaw = 35f;
            [Min(1f)] public float distance = 48f;
            [Min(0.1f)] public float panSpeed = 15f;
            [Min(0.1f)] public float zoomStep = 2f;
            [Min(1f)] public float minZoom = 10f;
            [Min(1f)] public float maxZoom = 25f;
            public float initialZoom = 19f;
            public Vector2 initialFocus = new(0f, -2f);
            public Vector2 minFocus = new(-23f, -19f);
            public Vector2 maxFocus = new(23f, 19f);

            public void Validate()
            {
                if (pitch < 15f || pitch > 80f || distance <= 0f || panSpeed <= 0f || zoomStep <= 0f ||
                    minZoom <= 0f || maxZoom < minZoom || initialZoom < minZoom || initialZoom > maxZoom ||
                    minFocus.x > maxFocus.x || minFocus.y > maxFocus.y)
                    throw new InvalidOperationException("Invalid RTS camera configuration.");
            }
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
            [Min(1f)] public float sprintCapacity = 100f;
            [Min(0.1f)] public float sprintDrainPerSecond = 40f;
            [Min(0.1f)] public float sprintRecoveryPerSecond = 25f;
            [Min(0.1f)] public float acceleration = 16f;
            [Min(0.1f)] public float angularSpeed = 540f;
            [Min(0.1f)] public float radius = 0.45f;
            [Min(0.1f)] public float height = 1.8f;
            [Min(0.01f)] public float stoppingDistance = 0.15f;
            [Min(0.1f)] public float formationSpacing = 1.8f;
            [Min(0.01f)] public float minimumSeparation = 1.35f;
            [Min(0.01f)] public float sampleRadius = 0.65f;
            [Min(1)] public int extraSearchRings = 3;

            public void Validate()
            {
                if (speed <= 0f || acceleration <= 0f || angularSpeed <= 0f || radius <= 0f || height < radius * 2f ||
                    stoppingDistance < 0f || formationSpacing < minimumSeparation ||
                    minimumSeparation < radius * 2f + stoppingDistance * 2f || sampleRadius <= 0f ||
                    extraSearchRings < 1 || !(sprintSpeedMultiplier >= 1f && float.IsFinite(sprintSpeedMultiplier)) ||
                    !IsPositiveFinite(sprintCapacity) || !IsPositiveFinite(sprintDrainPerSecond) ||
                    !IsPositiveFinite(sprintRecoveryPerSecond))
                    throw new InvalidOperationException("Invalid RTS movement configuration.");
            }

            private static bool IsPositiveFinite(float value) => value > 0f && float.IsFinite(value);
        }

        [SerializeField] private CameraConfiguration cameraSettings = new();
        [SerializeField] private SelectionConfiguration selectionSettings = new();
        [SerializeField] private MovementConfiguration movementSettings = new();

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
