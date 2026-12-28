Shader "TaskForce/Art/Weather42"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Varyings { float4 positionHCS:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            Varyings vert(Attributes v) { Varyings o; o.positionHCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;return o; }
            half4 frag(Varyings v):SV_Target
            {
                float2 d=abs(v.uv*2-1);
                half a=saturate(1-d.x*d.x)*saturate(1-d.y*d.y);
                return half4(v.color.rgb,v.color.a*a*a);
            }
            ENDHLSL
        }
    }
}
