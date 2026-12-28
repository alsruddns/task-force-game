using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        [SerializeField] private Light environmentSun;
        private float daylightIntensity;

        internal bool HasEnvironmentSun => environmentSun != null &&
            environmentSun.type == LightType.Directional && environmentSun.isActiveAndEnabled && daylightIntensity > 0;
        internal float DiagnosticSunIntensity => HasEnvironmentSun ? environmentSun.intensity : -1;

        private void InitializeSceneLighting()
        {
            if (environmentSun == null) return;
            daylightIntensity = environmentSun.intensity;
            ApplySceneLighting();
        }

        internal void ApplySceneLighting()
        {
            if (HasEnvironmentSun)
                environmentSun.intensity = daylightIntensity * Display.CameraScene.LightMultiplier;
        }
    }
}
