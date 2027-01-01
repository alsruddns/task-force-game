Shader "Hidden/TaskForce/Map01WorldExplorationShade"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Map01 exploration shade"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Shade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_ExplorationShade);
            float4 _ExplorationBounds;
            float4 _ExplorationCoarseTexel;
            float4 _ExplorationWorldStyle; // Maximum opacity, feather fraction, inverse opaque mask alpha.
            TEXTURE2D(_LayeredExplorationShade);
            float4 _LayeredExplorationBounds;

            half4 Shade(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(screenUV);
                #if UNITY_REVERSED_Z
                    if (depth <= 0.000001) return 0;
                #else
                    if (depth >= 0.999999) return 0;
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif

                float2 world = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP).xz;
                float2 uv = (world - _ExplorationBounds.xy) * _ExplorationBounds.zw;
                if (any(uv < 0) || any(uv > 1)) return 0;
                float2 localUV = (world - _LayeredExplorationBounds.xy) * _LayeredExplorationBounds.zw;
                bool hasDetail = _LayeredExplorationBounds.z > 0;
                bool useDetail = hasDetail && all(localUV >= 0) && all(localUV < 1);
                bool feather = _ExplorationWorldStyle.y > 0;
                half mask;
                if (useDetail)
                {
                    mask = feather
                        ? SAMPLE_TEXTURE2D(_LayeredExplorationShade, sampler_LinearClamp, localUV).a
                        : SAMPLE_TEXTURE2D(_LayeredExplorationShade, sampler_PointClamp, localUV).a;
                }
                else
                {
                    // Coarse texels underneath the detail patch are transparent for the minimap.
                    // Keep those texels out of the world filter just outside the patch.
                    float2 bleed = .5 * _ExplorationCoarseTexel.xy * _LayeredExplorationBounds.zw / _ExplorationBounds.zw;
                    bool touchesDetail = hasDetail && all(localUV >= -bleed) && all(localUV <= 1 + bleed);
                    feather = feather && !touchesDetail;
                    mask = feather
                        ? SAMPLE_TEXTURE2D(_ExplorationShade, sampler_LinearClamp, uv).a
                        : SAMPLE_TEXTURE2D(_ExplorationShade, sampler_PointClamp, uv).a;
                }

                half shade = saturate(mask * _ExplorationWorldStyle.z);
                if (feather)
                {
                    float halfWidth = .5 * _ExplorationWorldStyle.y;
                    shade = smoothstep(.5 - halfWidth, .5 + halfWidth, shade);
                }
                return half4(0, 0, 0, shade * _ExplorationWorldStyle.x);
            }
            ENDHLSL
        }
    }
}
