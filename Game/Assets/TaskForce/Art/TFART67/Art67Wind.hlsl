#ifndef TF_ART67_WIND_INCLUDED
#define TF_ART67_WIND_INCLUDED
// Original decorative visual motion. World space gives neighboring leaf cards continuous phase.
// Static roots and non-foliage submeshes never pass through this function.
float _TFArt67VisualSeconds;
float _TFArt67VisualStrength;
float3 Art67FoliagePosition(float3 positionOS)
{
    float3 p = TransformObjectToWorld(positionOS);
    float h = p.y;
    float a = lerp(0.055 * smoothstep(0.16, 0.85, h),
                   0.10 * smoothstep(0.16, 3.4, h), smoothstep(1.0, 2.0, h));
    float phase = p.x * 0.58 + p.z * 0.37;
    float fine = p.x * 1.1 - p.z * 0.84 + p.y * 0.33;
    float s = sin(_TFArt67VisualSeconds * 2.1 + phase);
    float q = sin(_TFArt67VisualSeconds * 3.65 + fine);
    float3 offset = a * (float3(1.0, 0.065, 0.30) * s + float3(0.19, 0.09, -0.22) * q);
    return TransformWorldToObject(p + offset * _TFArt67VisualStrength);
}
#endif
