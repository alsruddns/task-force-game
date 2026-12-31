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
            SAMPLER(sampler_ExplorationShade);
            float4 _ExplorationBounds;
            TEXTURE2D(_LayeredExplorationShade);
            SAMPLER(sampler_LayeredExplorationShade);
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
                half alpha = SAMPLE_TEXTURE2D(_ExplorationShade, sampler_ExplorationShade, uv).a;
                float2 localUV = (world - _LayeredExplorationBounds.xy) * _LayeredExplorationBounds.zw;
                if (_LayeredExplorationBounds.z > 0 && all(localUV >= 0) && all(localUV < 1))
                    alpha = SAMPLE_TEXTURE2D(_LayeredExplorationShade, sampler_LayeredExplorationShade, localUV).a;
                return half4(0, 0, 0, alpha);
            }
            ENDHLSL
        }
    }
}
