Shader "Hidden/TaskForce/Map01TerrainContamination"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float3 tierMarker : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 tierMarker : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.tierMarker = input.tierMarker;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 local = input.tierMarker.xy - 0.5;
                if (input.tierMarker.z < 0.5 || any(abs(local) > float2(0.26, 0.18)))
                    return input.color;

                float tier = round(input.tierMarker.z) - 1.0;
                // Safe cells use a dash. The six other tiers use one to six pips, top row first.
                float2 slot = (local + float2(0.225, 0.15)) / 0.15;
                float2 pip = floor(slot);
                float index = (1.0 - pip.y) * 3.0 + pip.x;
                bool showPip = all(pip >= 0.0) && pip.x < 3.0 && pip.y < 2.0 && index < tier &&
                    length(frac(slot) - 0.5) < 0.30;
                bool showDash = tier == 0.0 && all(abs(local) < float2(0.085, 0.022));
                return showPip || showDash ? half4(1, 1, 1, 1) : half4(0.05, 0.05, 0.05, 0.94);
            }
            ENDHLSL
        }
    }
}
