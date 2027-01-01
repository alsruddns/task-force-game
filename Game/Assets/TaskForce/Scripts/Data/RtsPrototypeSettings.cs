using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct StaminaPolicy
    {
        internal const float DefaultCapacity = 100f, DefaultDrain = 40f, DefaultRecovery = 25f;

        public float capacity, drainPerSecond, recoveryPerSecond;
        [System.Runtime.Serialization.OptionalField] public RunStaminaTuning running;

        internal bool Valid => Positive(capacity) && Positive(drainPerSecond) && Positive(recoveryPerSecond) &&
            (running.Enabled ? running.Valid : running.IsMissing);
        internal bool IsMissing => capacity == 0 && drainPerSecond == 0 && recoveryPerSecond == 0;
        internal bool CanRestore => Valid || IsMissing;
        internal StaminaPolicy WithFallback(StaminaPolicy fallback)
        {
            if (IsMissing) return fallback;
            var policy = this;
            if (policy.running.IsMissing) policy.running = fallback.running;
            return policy;
        }

        private static bool Positive(float value) => value > 0f && float.IsFinite(value);
    }

    [Serializable]
    internal struct RunStaminaTuning
    {
        [Serializable]
        internal struct Band
        {
            public float minimum, speedBonus, drain;
            internal bool Valid => float.IsFinite(minimum) && minimum >= 0 &&
                float.IsFinite(speedBonus) && speedBonus >= 0 && float.IsFinite(drain) && drain > 0;
        }

        public Band high, upper, middle, low, minimum;
        public float recoveryBelowLow, recoveryBelowUpper, recoveryUpper;
        public float warningAt, warningDuration, exhaustedDuration, rearmAt;

        internal static RunStaminaTuning Default => new()
        {
            high = new Band { minimum = 90, speedBonus = .35f, drain = 5 },
            upper = new Band { minimum = 80, speedBonus = .30f, drain = 8 },
            middle = new Band { minimum = 70, speedBonus = .25f, drain = 12 },
            low = new Band { minimum = 50, speedBonus = .20f, drain = 15 },
            minimum = new Band { minimum = 1, speedBonus = .10f, drain = 15 },
            recoveryBelowLow = 5, recoveryBelowUpper = 8, recoveryUpper = 10,
            warningAt = 1, warningDuration = .5f, exhaustedDuration = 5, rearmAt = 50
        };

        internal bool Enabled => warningDuration > 0;
        internal bool IsMissing => warningDuration == 0 && exhaustedDuration == 0 && high.drain == 0;
        internal bool Valid => high.Valid && upper.Valid && middle.Valid && low.Valid && minimum.Valid &&
            high.minimum > upper.minimum && upper.minimum > middle.minimum &&
            middle.minimum > low.minimum && low.minimum > minimum.minimum &&
            Positive(recoveryBelowLow) && Positive(recoveryBelowUpper) && Positive(recoveryUpper) &&
            Positive(warningAt) && warningAt >= minimum.minimum && warningAt < rearmAt &&
            Positive(rearmAt) && Positive(warningDuration) && Positive(exhaustedDuration);

        internal Band At(float stamina) => stamina >= high.minimum ? high : stamina >= upper.minimum ? upper :
            stamina >= middle.minimum ? middle : stamina >= low.minimum ? low : minimum;

        internal float RecoveryAt(float stamina) => stamina < low.minimum ? recoveryBelowLow :
            stamina < upper.minimum ? recoveryBelowUpper : recoveryUpper;

        private static bool Positive(float value) => float.IsFinite(value) && value > 0;
    }

    [Serializable]
    internal struct RunStaminaState
    {
        public float warningRemaining, exhaustedRemaining;
        public bool warningUsed;

        internal bool Valid => float.IsFinite(warningRemaining) && warningRemaining >= 0 &&
            float.IsFinite(exhaustedRemaining) && exhaustedRemaining >= 0 &&
            (warningRemaining == 0 || (warningUsed && exhaustedRemaining == 0)) &&
            (exhaustedRemaining == 0 || warningUsed);

        internal float Run(float stamina, float elapsed, RunStaminaTuning tuning, float costMultiplier)
        {
            if (elapsed <= 0 || exhaustedRemaining > 0) return stamina;
            if (warningRemaining <= 0 && !warningUsed)
            {
                float rate = tuning.At(stamina).drain * costMultiplier;
                float untilWarning = MathF.Max(0, (stamina - tuning.warningAt) / rate);
                if (elapsed < untilWarning) return stamina - rate * elapsed;
                stamina = MathF.Min(stamina, tuning.warningAt);
                elapsed -= untilWarning;
                warningUsed = true;
                warningRemaining = tuning.warningDuration;
            }

            if (warningRemaining > 0)
            {
                warningRemaining = MathF.Max(0, warningRemaining - elapsed);
                if (warningRemaining > 0) return stamina;
                stamina = 0;
            }
            else
                stamina = MathF.Max(0, stamina - tuning.At(stamina).drain * costMultiplier * elapsed);

            if (stamina <= 0) exhaustedRemaining = tuning.exhaustedDuration;
            return stamina;
        }

        internal float Walk(float elapsed)
        {
            if (elapsed <= 0) return 0;
            warningRemaining = 0;
            float held = MathF.Min(elapsed, exhaustedRemaining);
            exhaustedRemaining -= held;
            return elapsed - held;
        }

        internal void Rearm(float stamina, RunStaminaTuning tuning)
        {
            if (stamina < tuning.rearmAt) return;
            warningRemaining = 0;
            warningUsed = false;
        }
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

            [SerializeField] private RunStaminaTuning mapRunning = RunStaminaTuning.Default;

            internal StaminaPolicy MapStamina
            {
                get
                {
                    var policy = Stamina;
                    policy.running = mapRunning.IsMissing ? RunStaminaTuning.Default : mapRunning;
                    return policy;
                }
            }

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
                    !MapStamina.Valid)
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
