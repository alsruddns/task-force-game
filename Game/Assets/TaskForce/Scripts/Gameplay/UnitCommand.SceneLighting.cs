using UnityEngine;
using UnityEngine.Rendering;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        [SerializeField] private Light environmentSun;
        private float daylightIntensity;
        private Color ambientSky, ambientEquator, ambientGround;
        private AmbientMode originalAmbientMode;
        private (float Daylight, float Brightness, bool Match)? appliedSceneLight;

        internal bool HasEnvironmentSun => environmentSun != null &&
            environmentSun.type == LightType.Directional && environmentSun.isActiveAndEnabled && daylightIntensity > 0;
        internal float DiagnosticSunIntensity => HasEnvironmentSun ? environmentSun.intensity : -1;

        private void InitializeSceneLighting()
        {
            if (environmentSun == null) return;
            daylightIntensity = environmentSun.intensity;
            ambientSky = RenderSettings.ambientSkyColor;
            ambientEquator = RenderSettings.ambientEquatorColor;
            ambientGround = RenderSettings.ambientGroundColor;
            originalAmbientMode = RenderSettings.ambientMode;
            ApplySceneLighting();
        }

        internal void ApplySceneLighting()
        {
            if (!HasEnvironmentSun) return;
            var clock = ActiveEncounter?.WorldTime ?? TrainingEnvironment?.World;
            var lighting = (Daylight: clock?.Daylight ?? 1f, Brightness: Display.CameraScene.LightMultiplier, Match: clock != null);
            if (appliedSceneLight == lighting) return;

            environmentSun.intensity = daylightIntensity * Mathf.Lerp(.15f, 1f, lighting.Daylight) * lighting.Brightness;
            if (lighting.Match)
            {
                // Use the authored three-color ambient palette without recapturing the skybox every frame.
                RenderSettings.ambientMode = AmbientMode.Trilight;
                float ambient = Mathf.Lerp(.35f, 1f, lighting.Daylight) * lighting.Brightness;
                RenderSettings.ambientSkyColor = ambientSky * ambient;
                RenderSettings.ambientEquatorColor = ambientEquator * ambient;
                RenderSettings.ambientGroundColor = ambientGround * ambient;
            }
            else if (appliedSceneLight?.Match == true)
            {
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
                RenderSettings.ambientMode = originalAmbientMode;
            }
            appliedSceneLight = lighting;
        }
    }
}
